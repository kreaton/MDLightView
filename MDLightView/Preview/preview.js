// Runs inside every preview page. It routes local link clicks to the app, renders
// Mermaid diagrams, highlights code, restores the scroll position and reports when done.
(function () {
    const self = document.currentScript;
    const data = self.dataset;
    const post = message => window.chrome?.webview?.postMessage(message);

    function onLinkClick(event) {
        const link = event.target.closest?.('a[data-mdl-link]');
        if (!link || (event.type === 'auxclick' && event.button !== 1)) {
            return;
        }
        event.preventDefault();
        post({
            type: 'link',
            id: Number(link.dataset.mdlLink),
            newTab: event.button === 1 || event.ctrlKey
        });
    }

    document.addEventListener('click', onLinkClick);
    document.addEventListener('auxclick', onLinkClick);
    window.addEventListener('pageshow', event => {
        if (event.persisted) {
            post({ type: 'ready' });
        }
    });

    function addCopyButtons() {
        document.querySelectorAll('pre > code').forEach(code => {
            const button = document.createElement('button');
            button.type = 'button';
            button.className = 'mdl-copy';
            button.textContent = data.copy;
            button.addEventListener('click', async () => {
                try {
                    await navigator.clipboard.writeText(code.innerText);
                    button.textContent = data.copied;
                    button.classList.add('done');
                    setTimeout(() => {
                        button.textContent = data.copy;
                        button.classList.remove('done');
                    }, 1500);
                } catch (error) {
                    console.warn('Copy failed:', error);
                }
            });
            code.parentElement.append(button);
        });
    }

    function highlight() {
        if (!window.hljs) {
            return;
        }
        document.querySelectorAll('pre code:not([class~="language-mermaid" i])').forEach(block => {
            window.hljs.highlightElement(block);
        });
    }

    function showMermaidError(block, error) {
        console.warn('Mermaid:', error);
        const message = document.createElement('p');
        message.className = 'mermaid-error';
        message.textContent = data.mermaidError;
        block.before(message);
    }

    async function renderMermaid() {
        if (!data.mermaid) {
            return;
        }
        const blocks = document.querySelectorAll(
            'pre.mermaid, div.mermaid, pre:has(> code[class~="language-mermaid" i]), pre[lang="mermaid" i], .highlight-source-mermaid > pre'
        );
        if (blocks.length === 0) {
            return;
        }

        try {
            await new Promise((resolve, reject) => {
                const library = document.createElement('script');
                library.nonce = self.nonce;
                library.src = data.mermaid;
                library.onload = resolve;
                library.onerror = reject;
                document.head.append(library);
            });
        } catch (error) {
            blocks.forEach(block => showMermaidError(block, error));
            return;
        }

        const mermaid = window.mermaid;
        const theme = data.theme;
        const init = t => mermaid.initialize({
            startOnLoad: false,
            securityLevel: 'strict',
            suppressErrorRendering: true,
            theme: t
        });
        init(theme);

        const template = document.createElement('template');
        const serializer = new XMLSerializer();
        async function renderImage(id, source) {
            const { svg } = await mermaid.render(id, source);
            // Mermaid can emit HTML line breaks in SVG labels: reserialize them as XML for the image.
            template.innerHTML = svg;
            const root = template.content.querySelector('svg');
            const image = new Image();
            image.alt = root.querySelector(':scope > title')?.textContent || data.diagramLabel;
            const width = root.viewBox?.baseVal.width;
            if (width > 0) {
                image.width = Math.ceil(width);
            }
            image.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(serializer.serializeToString(root));
            await image.decode();
            return image;
        }

        const darkDiagrams = [];
        for (const [index, block] of blocks.entries()) {
            const id = 'mermaid-' + index;
            const source = block.querySelector('code')?.textContent ?? block.textContent;
            try {
                const image = await renderImage(id, source);
                const figure = document.createElement('figure');
                figure.className = theme === 'dark' ? 'mermaid-diagram mermaid-dark' : 'mermaid-diagram';
                figure.append(image);
                block.replaceWith(figure);
                if (theme === 'dark') {
                    darkDiagrams.push({ id, source, figure });
                }
            } catch (error) {
                showMermaidError(block, error);
            }
        }

        // Printing and PDF export always use light diagrams.
        if (darkDiagrams.length > 0) {
            let preparation;
            window.mdlPreparePrint = () => preparation ??= (async () => {
                init('default');
                for (const { id, source, figure } of darkDiagrams) {
                    try {
                        const image = await renderImage(id + '-print', source);
                        image.className = 'mermaid-print';
                        figure.append(image);
                    } catch (error) {
                        console.warn('Mermaid print:', error);
                    }
                }
            })();
        }
    }

    document.addEventListener('DOMContentLoaded', async () => {
        try {
            highlight();
            addCopyButtons();
            await renderMermaid();
        } finally {
            const y = Number(new URLSearchParams(location.search).get('y'));
            if (y > 0 && !location.hash) {
                window.scrollTo(0, y);
            } else if (location.hash) {
                document.getElementById(decodeURIComponent(location.hash.slice(1)))?.scrollIntoView();
            }
            post({ type: 'ready' });
        }
    }, { once: true });
})();
