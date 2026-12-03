module Gui

open System
open System.Drawing
open System.IO
open System.Windows.Forms
open Types

/// Creates a standard styled button for toolbar and action panels.
let private makeButton (text: string) (minWidth: int) (tabIndex: int) =
    let btn = new Button()
    btn.Text <- text
    btn.AutoSize <- true
    btn.AutoSizeMode <- AutoSizeMode.GrowAndShrink
    btn.MinimumSize <- Size(minWidth, 32)
    btn.Padding <- Padding(10, 4, 10, 4)
    btn.TabIndex <- tabIndex
    btn.Margin <- Padding(0, 0, 6, 0)
    btn.UseVisualStyleBackColor <- true
    btn

/// Displays an error message box consistently across all GUI handlers.
let private showError (msg: string) =
    MessageBox.Show(msg, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error) |> ignore

/// Builds and wires the main Windows Forms dictionary window.
let createMainForm () : Form =
    // Single source of truth for the dictionary state inside the GUI.
    let dictionary : Dictionary ref = ref Map.empty

    // Guard to ignore SelectionChanged events fired while rebuilding the grid rows.
    let mutable isUpdatingGrid = false

    // Main window configuration.
    let form = new Form()
    form.SuspendLayout()
    form.Text <- "Digital Dictionary"
    form.AutoScaleDimensions <- SizeF(96.0f, 96.0f)
    form.AutoScaleMode <- AutoScaleMode.Dpi
    form.Size <- Size(940, 620)
    form.MinimumSize <- Size(760, 500)
    form.StartPosition <- FormStartPosition.CenterScreen
    form.Font <- new Font("Segoe UI", 10.0f)

    // Root layout: top toolbar, center workspace (grid + editor), bottom status bar.
    let rootLayout = new TableLayoutPanel()
    rootLayout.Dock <- DockStyle.Fill
    rootLayout.Padding <- Padding(12)
    rootLayout.ColumnCount <- 1
    rootLayout.RowCount <- 3
    rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100.0f)) |> ignore
    rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore
    rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f)) |> ignore
    rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore

    // -------------------------------------------------------------------------
    // Top toolbar: Search input, Search / Clear-Show All, and Load / Save JSON
    // -------------------------------------------------------------------------
    let topBar = new TableLayoutPanel()
    topBar.Dock <- DockStyle.Fill
    topBar.AutoSize <- true
    topBar.AutoSizeMode <- AutoSizeMode.GrowAndShrink
    topBar.Margin <- Padding(0, 0, 0, 10)
    topBar.TabIndex <- 0
    topBar.ColumnCount <- 6
    topBar.RowCount <- 1
    topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)) |> ignore
    topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100.0f)) |> ignore
    topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)) |> ignore
    topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)) |> ignore
    topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)) |> ignore
    topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)) |> ignore
    topBar.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore

    let searchLabel = new Label()
    searchLabel.Text <- "Search:"
    searchLabel.AutoSize <- true
    searchLabel.Anchor <- AnchorStyles.Left
    searchLabel.Margin <- Padding(0, 0, 8, 0)
    searchLabel.TabStop <- false

    let searchBox = new TextBox()
    searchBox.Anchor <- AnchorStyles.Left ||| AnchorStyles.Right
    searchBox.PlaceholderText <- "Enter a word or keyword..."
    searchBox.Margin <- Padding(0, 3, 8, 3)
    searchBox.TabIndex <- 0

    let searchButton = makeButton "Search" 90 1
    searchButton.Anchor <- AnchorStyles.Left
    let clearButton = makeButton "Clear / Show All" 135 2
    clearButton.Anchor <- AnchorStyles.Left
    let loadButton = makeButton "Load..." 90 3
    loadButton.Anchor <- AnchorStyles.Left
    loadButton.Margin <- Padding(14, 0, 6, 0)
    let saveButton = makeButton "Save..." 90 4
    saveButton.Anchor <- AnchorStyles.Left
    saveButton.Margin <- Padding(0)

    topBar.Controls.Add(searchLabel, 0, 0)
    topBar.Controls.Add(searchBox, 1, 0)
    topBar.Controls.Add(searchButton, 2, 0)
    topBar.Controls.Add(clearButton, 3, 0)
    topBar.Controls.Add(loadButton, 4, 0)
    topBar.Controls.Add(saveButton, 5, 0)

    // -------------------------------------------------------------------------
    // Center workspace: Left DataGridView (entries) + Right editor panel
    // -------------------------------------------------------------------------
    let contentLayout = new TableLayoutPanel()
    contentLayout.Dock <- DockStyle.Fill
    contentLayout.Margin <- Padding(0)
    contentLayout.TabIndex <- 1
    contentLayout.ColumnCount <- 2
    contentLayout.RowCount <- 1
    contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60.0f)) |> ignore
    contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40.0f)) |> ignore
    contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f)) |> ignore

    // Read-only grid displaying Word and Definition columns.
    let entriesGrid = new DataGridView()
    entriesGrid.Dock <- DockStyle.Fill
    entriesGrid.Margin <- Padding(0, 0, 12, 0)
    entriesGrid.TabIndex <- 0
    entriesGrid.StandardTab <- true
    entriesGrid.ReadOnly <- true
    entriesGrid.AllowUserToAddRows <- false
    entriesGrid.AllowUserToDeleteRows <- false
    entriesGrid.AllowUserToResizeRows <- false
    entriesGrid.RowHeadersVisible <- false
    entriesGrid.MultiSelect <- false
    entriesGrid.SelectionMode <- DataGridViewSelectionMode.FullRowSelect
    entriesGrid.AutoSizeRowsMode <- DataGridViewAutoSizeRowsMode.AllCells
    entriesGrid.BackgroundColor <- SystemColors.Window
    entriesGrid.BorderStyle <- BorderStyle.Fixed3D

    let wordColumn = new DataGridViewTextBoxColumn()
    wordColumn.HeaderText <- "Word"
    wordColumn.Width <- 150
    wordColumn.MinimumWidth <- 100
    wordColumn.SortMode <- DataGridViewColumnSortMode.NotSortable

    let definitionColumn = new DataGridViewTextBoxColumn()
    definitionColumn.HeaderText <- "Definition"
    definitionColumn.AutoSizeMode <- DataGridViewAutoSizeColumnMode.Fill
    definitionColumn.DefaultCellStyle.WrapMode <- DataGridViewTriState.True
    definitionColumn.SortMode <- DataGridViewColumnSortMode.NotSortable

    entriesGrid.Columns.Add(wordColumn) |> ignore
    entriesGrid.Columns.Add(definitionColumn) |> ignore

    // Right panel: Word input, multiline Definition input, and Add/Update/Delete buttons.
    let editorGroup = new GroupBox()
    editorGroup.Text <- "Word Details"
    editorGroup.Dock <- DockStyle.Fill
    editorGroup.Padding <- Padding(10)
    editorGroup.Margin <- Padding(0)
    editorGroup.TabIndex <- 1
    editorGroup.TabStop <- false

    let editorLayout = new TableLayoutPanel()
    editorLayout.Dock <- DockStyle.Fill
    editorLayout.TabIndex <- 0
    editorLayout.ColumnCount <- 1
    editorLayout.RowCount <- 5
    editorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100.0f)) |> ignore
    editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore
    editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore
    editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore
    editorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f)) |> ignore
    editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore

    let wordLabel = new Label()
    wordLabel.Text <- "Word:"
    wordLabel.AutoSize <- true
    wordLabel.Margin <- Padding(0, 0, 0, 4)
    wordLabel.TabStop <- false

    let wordBox = new TextBox()
    wordBox.Dock <- DockStyle.Fill
    wordBox.Margin <- Padding(0, 0, 0, 10)
    wordBox.TabIndex <- 0

    let definitionLabel = new Label()
    definitionLabel.Text <- "Definition:"
    definitionLabel.AutoSize <- true
    definitionLabel.Margin <- Padding(0, 0, 0, 4)
    definitionLabel.TabStop <- false

    let definitionBox = new TextBox()
    definitionBox.Dock <- DockStyle.Fill
    definitionBox.Multiline <- true
    definitionBox.ScrollBars <- ScrollBars.Vertical
    definitionBox.WordWrap <- true
    definitionBox.Margin <- Padding(0, 0, 0, 12)
    definitionBox.TabIndex <- 1

    let actionPanel = new TableLayoutPanel()
    actionPanel.Dock <- DockStyle.Fill
    actionPanel.AutoSize <- true
    actionPanel.AutoSizeMode <- AutoSizeMode.GrowAndShrink
    actionPanel.Margin <- Padding(0)
    actionPanel.TabIndex <- 2
    actionPanel.ColumnCount <- 3
    actionPanel.RowCount <- 1
    actionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f)) |> ignore
    actionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f)) |> ignore
    actionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f)) |> ignore
    actionPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore

    let addButton = makeButton "Add" 0 0
    addButton.Dock <- DockStyle.Fill
    addButton.Padding <- Padding(6, 4, 6, 4)
    addButton.Margin <- Padding(0, 0, 6, 0)

    let updateButton = makeButton "Update" 0 1
    updateButton.Dock <- DockStyle.Fill
    updateButton.Padding <- Padding(6, 4, 6, 4)
    updateButton.Margin <- Padding(0, 0, 6, 0)

    let deleteButton = makeButton "Delete" 0 2
    deleteButton.Dock <- DockStyle.Fill
    deleteButton.Padding <- Padding(6, 4, 6, 4)
    deleteButton.Margin <- Padding(0)

    actionPanel.Controls.Add(addButton, 0, 0)
    actionPanel.Controls.Add(updateButton, 1, 0)
    actionPanel.Controls.Add(deleteButton, 2, 0)

    editorLayout.Controls.Add(wordLabel, 0, 0)
    editorLayout.Controls.Add(wordBox, 0, 1)
    editorLayout.Controls.Add(definitionLabel, 0, 2)
    editorLayout.Controls.Add(definitionBox, 0, 3)
    editorLayout.Controls.Add(actionPanel, 0, 4)
    editorGroup.Controls.Add(editorLayout)

    contentLayout.Controls.Add(entriesGrid, 0, 0)
    contentLayout.Controls.Add(editorGroup, 1, 0)

    // -------------------------------------------------------------------------
    // Bottom status bar: feedback label for startup, counts, and operations
    // -------------------------------------------------------------------------
    let statusLabel = new Label()
    statusLabel.AutoSize <- true
    statusLabel.Dock <- DockStyle.Fill
    statusLabel.MinimumSize <- Size(0, 28)
    statusLabel.Margin <- Padding(0, 10, 0, 0)
    statusLabel.Padding <- Padding(8, 5, 8, 5)
    statusLabel.BackColor <- SystemColors.ControlLight
    statusLabel.BorderStyle <- BorderStyle.FixedSingle
    statusLabel.TextAlign <- ContentAlignment.MiddleLeft
    statusLabel.TabIndex <- 2
    statusLabel.TabStop <- false

    rootLayout.Controls.Add(topBar, 0, 0)
    rootLayout.Controls.Add(contentLayout, 0, 1)
    rootLayout.Controls.Add(statusLabel, 0, 2)
    form.Controls.Add(rootLayout)
    form.ResumeLayout(false)
    form.PerformLayout()

    // -------------------------------------------------------------------------
    // UI helper functions (never mutate Map; only replace dictionary.Value)
    // -------------------------------------------------------------------------
    let displayEntries (entries: (string * string) list) =
        isUpdatingGrid <- true
        try
            entriesGrid.Rows.Clear()
            for (word, definition) in entries do
                entriesGrid.Rows.Add([| box word; box definition |]) |> ignore
            entriesGrid.ClearSelection()
        finally
            isUpdatingGrid <- false

    let refreshList () =
        dictionary.Value |> Map.toList |> displayEntries

    let clearInputs () =
        wordBox.Clear()
        definitionBox.Clear()

    let populateFromSelectedRow () =
        if not isUpdatingGrid && entriesGrid.SelectedRows.Count > 0 then
            let row = entriesGrid.SelectedRows[0]
            let cellText (idx: int) =
                let v = row.Cells[idx].Value
                if isNull v then "" else string v
            wordBox.Text <- cellText 0
            definitionBox.Text <- cellText 1

    let applyDictionaryResult (statusMessage: string) (shouldClearInputs: bool) (result: Result<Dictionary, string>) =
        match result with
        | Ok newMap ->
            dictionary.Value <- newMap
            searchBox.Clear()
            if shouldClearInputs then clearInputs ()
            refreshList ()
            statusLabel.Text <- statusMessage
        | Error msg ->
            showError msg

    // -------------------------------------------------------------------------
    // Event handlers: grid selection and all dictionary actions
    // -------------------------------------------------------------------------
    entriesGrid.SelectionChanged.Add(fun _ -> populateFromSelectedRow ())
    entriesGrid.CellClick.Add(fun _ -> populateFromSelectedRow ())

    // Add button: trims inputs and delegates to DictAdd.addWord.
    addButton.Click.Add(fun _ ->
        let word = wordBox.Text.Trim()
        let definition = definitionBox.Text.Trim()
        DictAdd.addWord word definition dictionary.Value
        |> applyDictionaryResult $"Added '{word}'." true)

    // Update button: trims inputs and delegates to DictUpdate.updateWord.
    updateButton.Click.Add(fun _ ->
        let word = wordBox.Text.Trim()
        let newDefinition = definitionBox.Text.Trim()
        DictUpdate.updateWord word newDefinition dictionary.Value
        |> applyDictionaryResult $"Updated '{word}'." false)

    // Delete button: trims word and delegates to DictAdd.deleteWord.
    deleteButton.Click.Add(fun _ ->
        let word = wordBox.Text.Trim()
        DictAdd.deleteWord word dictionary.Value
        |> applyDictionaryResult $"Deleted '{word}'." true)

    // Search button (and Enter inside searchBox): delegates to DictSearch.search.
    let runSearch () =
        let query = searchBox.Text.Trim()
        let results = DictSearch.search query dictionary.Value
        displayEntries results
        statusLabel.Text <- sprintf "Showing %d matching word(s)." results.Length

    searchButton.Click.Add(fun _ -> runSearch ())

    searchBox.KeyDown.Add(fun e ->
        if e.KeyCode = Keys.Enter then
            e.SuppressKeyPress <- true
            runSearch ())

    // Clear / Show All button: resets search/input fields and shows all entries.
    clearButton.Click.Add(fun _ ->
        searchBox.Clear()
        clearInputs ()
        refreshList ()
        statusLabel.Text <- sprintf "Showing all %d word(s)." dictionary.Value.Count)

    // Save button: prompts for a JSON path and delegates to DictIO.saveToFile.
    saveButton.Click.Add(fun _ ->
        use dialog = new SaveFileDialog()
        dialog.Title <- "Save Dictionary"
        dialog.Filter <- "JSON files (*.json)|*.json"
        dialog.DefaultExt <- "json"
        dialog.FileName <- Path.GetFileName(DictIO.defaultFilePath)
        dialog.RestoreDirectory <- true

        if dialog.ShowDialog(form) = DialogResult.OK then
            match DictIO.saveToFile dialog.FileName dictionary.Value with
            | Ok () ->
                statusLabel.Text <- sprintf "Saved %d words to '%s'." dictionary.Value.Count (Path.GetFileName(dialog.FileName))
            | Error msg ->
                showError msg)

    // Load button: prompts for a JSON path and delegates to DictIO.loadFromFile.
    loadButton.Click.Add(fun _ ->
        use dialog = new OpenFileDialog()
        dialog.Title <- "Load Dictionary"
        dialog.Filter <- "JSON files (*.json)|*.json"
        dialog.DefaultExt <- "json"
        dialog.FileName <- Path.GetFileName(DictIO.defaultFilePath)
        dialog.RestoreDirectory <- true

        if dialog.ShowDialog(form) = DialogResult.OK then
            match DictIO.loadFromFile dialog.FileName with
            | Ok loaded ->
                dictionary.Value <- loaded
                searchBox.Clear()
                clearInputs ()
                refreshList ()
                statusLabel.Text <- sprintf "Loaded %d words from '%s'." loaded.Count (Path.GetFileName(dialog.FileName))
            | Error msg ->
                showError msg)

    // -------------------------------------------------------------------------
    // Startup load: automatically load default dictionary.json on form creation
    // -------------------------------------------------------------------------
    match DictIO.loadFromFile DictIO.defaultFilePath with
    | Ok loaded ->
        dictionary.Value <- loaded
        refreshList ()
        statusLabel.Text <- sprintf "Loaded %d words" loaded.Count
    | Error msg ->
        dictionary.Value <- Map.empty
        refreshList ()
        statusLabel.Text <- msg

    form
