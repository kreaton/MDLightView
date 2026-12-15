using System.Globalization;
using System.Windows.Markup;

namespace MDLightView.Services;

/// <summary>UI strings in English, Italian and Danish. Chosen once at startup.</summary>
public static class Loc
{
    private static int _language; // 0 = English, 1 = Italian, 2 = Danish

    public static string HtmlLanguage => _language switch { 1 => "it", 2 => "da", _ => "en" };

    public static void Initialize(LanguagePreference preference)
    {
        _language = preference switch
        {
            LanguagePreference.English => 0,
            LanguagePreference.Italian => 1,
            LanguagePreference.Danish => 2,
            _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
            {
                "it" => 1,
                "da" => 2,
                _ => 0
            }
        };
    }

    public static string Get(string key) =>
        Strings.TryGetValue(key, out var s) ? _language switch { 1 => s.It, 2 => s.Da, _ => s.En } : key;

    public static string Format(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);

    private static readonly Dictionary<string, (string En, string It, string Da)> Strings = new()
    {
        // Toolbar and window
        ["Open"] = ("Open", "Apri", "Åbn"),
        ["OpenTip"] = ("Open Markdown files (Ctrl+O)", "Apri file Markdown (Ctrl+O)", "Åbn Markdown-filer (Ctrl+O)"),
        ["Recent"] = ("Recent", "Recenti", "Seneste"),
        ["RecentTip"] = ("Recently opened files", "File aperti di recente", "Senest åbnede filer"),
        ["Back"] = ("Back (Alt+Left)", "Indietro (Alt+Sinistra)", "Tilbage (Alt+Venstre)"),
        ["Forward"] = ("Forward (Alt+Right)", "Avanti (Alt+Destra)", "Frem (Alt+Højre)"),
        ["Reload"] = ("Reload (F5)", "Ricarica (F5)", "Genindlæs (F5)"),
        ["Print"] = ("Print (Ctrl+P)", "Stampa (Ctrl+P)", "Udskriv (Ctrl+P)"),
        ["ExportPdf"] = ("Export to PDF (Ctrl+E)", "Esporta in PDF (Ctrl+E)", "Eksportér til PDF (Ctrl+E)"),
        ["SettingsTip"] = ("Settings (Ctrl+,)", "Impostazioni (Ctrl+,)", "Indstillinger (Ctrl+,)"),
        ["AboutTip"] = ("About MD LightView (F1)", "Informazioni su MD LightView (F1)", "Om MD LightView (F1)"),
        ["RendererTip"] = ("Markdown renderer", "Motore di rendering Markdown", "Markdown-renderer"),
        ["RendererMarkdig"] = ("Markdig (local)", "Markdig (locale)", "Markdig (lokal)"),
        ["RendererGitHub"] = ("GitHub API (online)", "API GitHub (online)", "GitHub API (online)"),
        ["CloseTab"] = ("Close tab (Ctrl+W)", "Chiudi scheda (Ctrl+W)", "Luk fane (Ctrl+W)"),
        ["CloseOthers"] = ("Close other tabs", "Chiudi le altre schede", "Luk andre faner"),
        ["CopyPath"] = ("Copy file path", "Copia percorso file", "Kopiér filsti"),
        ["RevealInExplorer"] = ("Show in File Explorer", "Mostra in Esplora file", "Vis i Stifinder"),
        ["NoRecentFiles"] = ("No recent files", "Nessun file recente", "Ingen seneste filer"),
        ["ClearRecent"] = ("Clear list", "Svuota elenco", "Ryd listen"),
        ["Missing"] = ("{0} (missing)", "{0} (mancante)", "{0} (mangler)"),
        ["SettingsTab"] = ("Settings", "Impostazioni", "Indstillinger"),
        ["AboutTab"] = ("About", "Informazioni", "Om"),
        ["StartTitle"] = ("Open a Markdown document", "Apri un documento Markdown", "Åbn et Markdown-dokument"),
        ["StartHint"] = ("Drag files or a folder onto this window, or", "Trascina file o una cartella su questa finestra, oppure", "Træk filer eller en mappe ind i vinduet, eller"),
        ["OpenFiles"] = ("Open files…", "Apri file…", "Åbn filer…"),
        ["RecentTitle"] = ("Recent files", "File recenti", "Seneste filer"),
        ["Loading"] = ("Rendering…", "Rendering…", "Renderer…"),
        ["FromCache"] = ("GitHub render from cache", "Rendering GitHub dalla cache", "GitHub-rendering fra cache"),
        ["MarkdownFilter"] = ("Markdown files|*.md;*.markdown;*.mdown;*.mkd;*.mkdn;*.mdx|Text files|*.txt|All files|*.*",
                              "File Markdown|*.md;*.markdown;*.mdown;*.mkd;*.mkdn;*.mdx|File di testo|*.txt|Tutti i file|*.*",
                              "Markdown-filer|*.md;*.markdown;*.mdown;*.mkd;*.mkdn;*.mdx|Tekstfiler|*.txt|Alle filer|*.*"),
        ["PdfFilter"] = ("PDF files|*.pdf", "File PDF|*.pdf", "PDF-filer|*.pdf"),
        ["ExportPdfTitle"] = ("Export to PDF", "Esporta in PDF", "Eksportér til PDF"),
        ["PdfSaved"] = ("Saved {0}.\n\nOpen it now?", "Salvato {0}.\n\nAprirlo ora?", "Gemt {0}.\n\nVil du åbne den nu?"),
        ["PdfFailed"] = ("The PDF could not be created: {0}", "Impossibile creare il PDF: {0}", "PDF'en kunne ikke oprettes: {0}"),
        ["PrintFailed"] = ("Printing failed: {0}", "Stampa non riuscita: {0}", "Udskrivning mislykkedes: {0}"),
        ["FileNotFound"] = ("File not found: {0}", "File non trovato: {0}", "Filen blev ikke fundet: {0}"),
        ["FileReadError"] = ("Could not read {0}: {1}", "Impossibile leggere {0}: {1}", "Kunne ikke læse {0}: {1}"),
        ["FileGone"] = ("The file was deleted or moved.", "Il file è stato eliminato o spostato.", "Filen er slettet eller flyttet."),
        ["OpenFailed"] = ("Could not open {0}: {1}", "Impossibile aprire {0}: {1}", "Kunne ikke åbne {0}: {1}"),
        ["GitHubPrivacy"] = ("GitHub API mode sends the document's text to GitHub to be rendered. Use it only for documents you are allowed to share.\n\nSwitch to the GitHub API?",
                             "La modalità API GitHub invia il testo del documento a GitHub per il rendering. Usala solo per documenti che puoi condividere.\n\nPassare all'API GitHub?",
                             "GitHub API-tilstand sender dokumentets tekst til GitHub til rendering. Brug den kun til dokumenter, du må dele.\n\nSkift til GitHub API?"),
        ["Privacy"] = ("Privacy", "Privacy", "Privatliv"),
        ["WebViewMissing"] = ("MD LightView needs the Microsoft Edge WebView2 Runtime, which is not installed.\n\nOpen the download page?",
                              "MD LightView richiede Microsoft Edge WebView2 Runtime, che non è installato.\n\nAprire la pagina di download?",
                              "MD LightView kræver Microsoft Edge WebView2 Runtime, som ikke er installeret.\n\nVil du åbne download-siden?"),
        ["WebViewFailed"] = ("The preview could not start: {0}", "Impossibile avviare l'anteprima: {0}", "Forhåndsvisningen kunne ikke starte: {0}"),
        ["ErrGitHubRateLimit"] = ("GitHub refused the request, probably because of its hourly limit for anonymous use. Try again later or switch to Markdig.",
                                  "GitHub ha rifiutato la richiesta, probabilmente per il limite orario per l'uso anonimo. Riprova più tardi o passa a Markdig.",
                                  "GitHub afviste anmodningen, sandsynligvis på grund af grænsen pr. time for anonym brug. Prøv igen senere, eller skift til Markdig."),
        ["ErrGitHubTimeout"] = ("GitHub did not answer in time.", "GitHub non ha risposto in tempo.", "GitHub svarede ikke i tide."),
        ["ErrGitHubTitle"] = ("Could not render with GitHub", "Rendering con GitHub non riuscito", "Kunne ikke rendere med GitHub"),
        ["ErrRenderTitle"] = ("Rendering failed", "Rendering non riuscito", "Rendering mislykkedes"),
        ["ErrShownAsText"] = ("The file is shown as plain text.", "Il file viene mostrato come testo semplice.", "Filen vises som ren tekst."),
        ["MermaidLabel"] = ("Diagram", "Diagramma", "Diagram"),
        ["MermaidError"] = ("This Mermaid diagram could not be drawn.", "Impossibile disegnare questo diagramma Mermaid.", "Dette Mermaid-diagram kunne ikke tegnes."),
        ["CodeCopy"] = ("Copy", "Copia", "Kopiér"),
        ["CodeCopied"] = ("Copied", "Copiato", "Kopieret"),

        // Settings page
        ["SecAppearance"] = ("Appearance", "Aspetto", "Udseende"),
        ["Theme"] = ("Theme", "Tema", "Tema"),
        ["ThemeSystem"] = ("Use Windows setting", "Usa impostazione di Windows", "Brug Windows-indstilling"),
        ["ThemeLight"] = ("Light", "Chiaro", "Lyst"),
        ["ThemeDark"] = ("Dark", "Scuro", "Mørkt"),
        ["Language"] = ("Language", "Lingua", "Sprog"),
        ["LangAuto"] = ("Use Windows language", "Usa la lingua di Windows", "Brug Windows-sprog"),
        ["LangRestart"] = ("The new language is used the next time MD LightView starts.", "La nuova lingua verrà usata al prossimo avvio di MD LightView.", "Det nye sprog bruges, næste gang MD LightView starter."),
        ["SecRendering"] = ("Rendering", "Rendering", "Rendering"),
        ["Renderer"] = ("Renderer", "Motore di rendering", "Renderer"),
        ["RendererNote"] = ("Markdig renders on this PC and works offline. The GitHub API sends the text to GitHub.",
                            "Markdig esegue il rendering su questo PC e funziona offline. L'API GitHub invia il testo a GitHub.",
                            "Markdig renderer på denne pc og virker offline. GitHub API sender teksten til GitHub."),
        ["HardBreaks"] = ("Treat single line breaks as line breaks", "Considera i singoli a capo come interruzioni di riga", "Behandl enkelte linjeskift som linjeskift"),
        ["SyntaxHighlighting"] = ("Highlight code blocks", "Evidenzia i blocchi di codice", "Fremhæv kodeblokke"),
        ["MermaidDiagrams"] = ("Draw Mermaid diagrams", "Disegna i diagrammi Mermaid", "Tegn Mermaid-diagrammer"),
        ["RemoteImages"] = ("Load images from the internet", "Carica immagini da internet", "Indlæs billeder fra internettet"),
        ["RemoteImagesNote"] = ("Turn this off to stop documents from contacting web servers when they open.",
                                "Disattiva per impedire ai documenti di contattare server web all'apertura.",
                                "Slå fra for at forhindre dokumenter i at kontakte webservere, når de åbnes."),
        ["SecBehavior"] = ("Behavior", "Comportamento", "Adfærd"),
        ["AutoReload"] = ("Reload documents when they change on disk", "Ricarica i documenti quando cambiano su disco", "Genindlæs dokumenter, når de ændres på disken"),
        ["LinksInNewTab"] = ("Open links to other documents in a new tab", "Apri i link ad altri documenti in una nuova scheda", "Åbn links til andre dokumenter i en ny fane"),
        ["LinksInNewTabNote"] = ("Ctrl+click or middle-click always opens a new tab.", "Ctrl+clic o clic centrale apre sempre una nuova scheda.", "Ctrl+klik eller midterklik åbner altid en ny fane."),
        ["SingleInstance"] = ("Open files in the existing window", "Apri i file nella finestra esistente", "Åbn filer i det eksisterende vindue"),
        ["RestoreSession"] = ("Reopen the last session's tabs at startup", "Riapri le schede dell'ultima sessione all'avvio", "Genåbn faner fra sidste session ved start"),
        ["RememberWindow"] = ("Remember window size and position", "Ricorda dimensione e posizione della finestra", "Husk vinduets størrelse og placering"),
        ["SecRecent"] = ("Recent files", "File recenti", "Seneste filer"),
        ["MaxRecent"] = ("Files to remember", "File da ricordare", "Antal filer at huske"),
        ["SecCache"] = ("GitHub render cache", "Cache dei rendering GitHub", "Cache til GitHub-renderinger"),
        ["CacheDays"] = ("Keep renders for (days)", "Conserva i rendering per (giorni)", "Gem renderinger i (dage)"),
        ["CacheSize"] = ("Maximum size (MB)", "Dimensione massima (MB)", "Maksimal størrelse (MB)"),
        ["CacheInfo"] = ("{0} files, {1:F1} MB", "{0} file, {1:F1} MB", "{0} filer, {1:F1} MB"),
        ["ClearCache"] = ("Clear cache", "Svuota cache", "Ryd cache"),
        ["SecPdf"] = ("Print and PDF", "Stampa e PDF", "Udskrift og PDF"),
        ["PdfMargin"] = ("PDF page margin (mm)", "Margine pagina PDF (mm)", "PDF-sidemargen (mm)"),
        ["Reset"] = ("Reset to defaults", "Ripristina predefiniti", "Nulstil til standard"),
        ["ResetConfirm"] = ("Reset all settings to their defaults?", "Ripristinare tutte le impostazioni predefinite?", "Vil du nulstille alle indstillinger til standard?"),
        ["SettingsSaved"] = ("Changes are saved and applied right away.", "Le modifiche vengono salvate e applicate subito.", "Ændringer gemmes og anvendes med det samme."),

        // About page
        ["Tagline"] = ("A light, tabbed Markdown viewer for Windows.", "Un visualizzatore Markdown leggero, a schede, per Windows.", "En let Markdown-viser med faner til Windows."),
        ["VersionFormat"] = ("Version {0}", "Versione {0}", "Version {0}"),
        ["CreditsTitle"] = ("Credits", "Riconoscimenti", "Tak til"),
        ["CreditsLead"] = ("MD LightView is based on MDViewer by Nicola Carpanese.", "MD LightView è basato su MDViewer di Nicola Carpanese.", "MD LightView bygger på MDViewer af Nicola Carpanese."),
        ["CreditsBody"] = ("Its local rendering, HTML sanitizing, Mermaid diagrams, local link and image handling, and print-ready dark mode all come from his work. Thank you, Nicola.",
                           "Il rendering locale, la sanificazione HTML, i diagrammi Mermaid, la gestione di link e immagini locali e la modalità scura pronta per la stampa derivano dal suo lavoro. Grazie, Nicola.",
                           "Den lokale rendering, HTML-rensning, Mermaid-diagrammer, håndtering af lokale links og billeder og den udskriftsvenlige mørke tilstand stammer alle fra hans arbejde. Tak, Nicola."),
        ["CreditsLicense"] = ("MDViewer is © 2025 Nicola Carpanese and released under the MIT License.", "MDViewer è © 2025 Nicola Carpanese, rilasciato con licenza MIT.", "MDViewer er © 2025 Nicola Carpanese og udgivet under MIT-licensen."),
        ["ViewMDViewer"] = ("MDViewer on GitHub", "MDViewer su GitHub", "MDViewer på GitHub"),
        ["ThirdParty"] = ("Open source components", "Componenti open source", "Open source-komponenter"),
        ["Shortcuts"] = ("Keyboard shortcuts", "Scorciatoie da tastiera", "Tastaturgenveje"),
        ["ScOpen"] = ("Open files", "Apri file", "Åbn filer"),
        ["ScClose"] = ("Close tab", "Chiudi scheda", "Luk fane"),
        ["ScReopen"] = ("Reopen closed tab", "Riapri scheda chiusa", "Genåbn lukket fane"),
        ["ScSwitch"] = ("Next / previous tab", "Scheda successiva / precedente", "Næste / forrige fane"),
        ["ScGoTo"] = ("Go to tab 1–9", "Vai alla scheda 1–9", "Gå til fane 1–9"),
        ["ScReload"] = ("Reload", "Ricarica", "Genindlæs"),
        ["ScPrint"] = ("Print", "Stampa", "Udskriv"),
        ["ScPdf"] = ("Export to PDF", "Esporta in PDF", "Eksportér til PDF"),
        ["ScBackForward"] = ("Back / forward", "Indietro / avanti", "Tilbage / frem"),
        ["ScFind"] = ("Find in page", "Trova nella pagina", "Søg på siden"),
        ["ScZoom"] = ("Zoom in / out / reset", "Zoom avanti / indietro / ripristina", "Zoom ind / ud / nulstil"),
        ["ScSettings"] = ("Settings", "Impostazioni", "Indstillinger"),
        ["DataFolder"] = ("Settings folder", "Cartella impostazioni", "Mappe med indstillinger"),
        ["MadeBy"] = ("Made by Per Hejndorf, with Claude (Anthropic).", "Realizzato da Per Hejndorf, con Claude (Anthropic).", "Lavet af Per Hejndorf, med Claude (Anthropic)."),
        ["CheckUpdates"] = ("Check for updates", "Cerca aggiornamenti", "Søg efter opdateringer"),
        ["AutoUpdateNote"] = ("New versions download in the background and install when you close the app.",
                              "Le nuove versioni vengono scaricate in background e installate alla chiusura dell'app.",
                              "Nye versioner hentes i baggrunden og installeres, når du lukker appen."),
        ["UpdateDevBuild"] = ("Updates work in the installed app, not in a development build.", "Gli aggiornamenti funzionano nell'app installata, non in una build di sviluppo.", "Opdateringer virker i den installerede app, ikke i en udviklingsversion."),
        ["UpdateLatest"] = ("You have the latest version.", "Hai già l'ultima versione.", "Du har den nyeste version."),
        ["UpdateAvailable"] = ("Version {0} is available. Download and install it now?", "È disponibile la versione {0}. Scaricarla e installarla ora?", "Version {0} er klar. Vil du hente og installere den nu?"),
        ["UpdateFailed"] = ("The update check failed: {0}", "Controllo aggiornamenti non riuscito: {0}", "Søgningen efter opdateringer mislykkedes: {0}"),

        // Markdown file association
        ["SecAssoc"] = ("Markdown files", "File Markdown", "Markdown-filer"),
        ["AssocToggle"] = ("Open Markdown files (.md) with MD LightView", "Apri i file Markdown (.md) con MD LightView", "Åbn Markdown-filer (.md) med MD LightView"),
        ["AssocIsDefault"] = ("MD LightView opens .md files when you double-click them.", "MD LightView apre i file .md quando fai doppio clic.", "MD LightView åbner .md-filer, når du dobbeltklikker på dem."),
        ["AssocIsRegistered"] = ("MD LightView is in the Open with list, but another app is the default. Choose MD LightView in Windows Settings to make it the default.",
                                 "MD LightView è nell'elenco Apri con, ma un'altra app è predefinita. Scegli MD LightView nelle Impostazioni di Windows per renderla predefinita.",
                                 "MD LightView er på listen Åbn med, men en anden app er standard. Vælg MD LightView i Windows-indstillinger for at gøre den til standard."),
        ["AssocNotRegistered"] = ("Markdown files open with the app Windows has chosen for them.", "I file Markdown si aprono con l'app scelta da Windows.", "Markdown-filer åbnes med den app, Windows har valgt til dem."),
        ["AssocChooseDefault"] = ("Choose default app in Windows…", "Scegli l'app predefinita in Windows…", "Vælg standardapp i Windows…"),
        ["AssocTypeName"] = ("Markdown document", "Documento Markdown", "Markdown-dokument"),
        ["AssocOffer"] = ("Do you want MD LightView to open Markdown (.md) files when you double-click them?\n\nYou can change this later in Settings.",
                          "Vuoi che MD LightView apra i file Markdown (.md) con un doppio clic?\n\nPuoi cambiarlo in seguito nelle Impostazioni.",
                          "Vil du have, at MD LightView åbner Markdown-filer (.md), når du dobbeltklikker på dem?\n\nDu kan ændre det senere under Indstillinger."),
        ["AssocConfirmInWindows"] = ("Another app is already the default for .md files, and only you can change that. Windows Settings opens next: choose MD LightView for .md there.",
                                     "Un'altra app è già predefinita per i file .md e solo tu puoi cambiarlo. Ora si aprono le Impostazioni di Windows: scegli lì MD LightView per .md.",
                                     "En anden app er allerede standard for .md-filer, og kun du kan ændre det. Windows-indstillinger åbner nu: vælg MD LightView til .md der."),
        ["AssocFailed"] = ("The file association could not be saved: {0}", "Impossibile salvare l'associazione dei file: {0}", "Filtilknytningen kunne ikke gemmes: {0}"),
    };
}

/// <summary>XAML access to UI strings: <c>Text="{l:Loc Open}"</c>.</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension(string key) : MarkupExtension
{
    public string Key { get; set; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) => Loc.Get(Key);
}
