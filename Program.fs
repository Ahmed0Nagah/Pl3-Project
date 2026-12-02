open System
open System.Windows.Forms

// WinForms requires a Single-Threaded Apartment (STA) on the UI thread for
// controls and common file dialogs (OpenFileDialog / SaveFileDialog) to work.
[<STAThread>]
[<EntryPoint>]
let main _argv =
    // Enable modern visual styles, consistent text rendering, and DPI awareness.
    Application.EnableVisualStyles()
    Application.SetCompatibleTextRenderingDefault(false)
    Application.SetHighDpiMode(HighDpiMode.SystemAware) |> ignore

    // Build the main dictionary window and start the WinForms message loop.
    use mainForm = Gui.createMainForm ()
    Application.Run(mainForm)
    0
