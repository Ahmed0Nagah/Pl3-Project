# INTEGRATION.md: How to connect your function to the GUI

This file is the **contract** between the logic parts (written by each teammate) and the Windows Forms GUI. If everyone follows it, connecting everything at the end takes minutes, not hours.

> **Golden rule:** nobody changes a signature below without telling the whole group first.

## 1. Who owns what

| Area | Owner | Module / File | Functions / Exports | 
| ----- | ----- | ----- | ----- | 
| Map storage + base types | Leader | `Types.fs` | `Dictionary` type (extracted from `Program.fs`) | 
| Add + Delete | Ahmed Mostafa (Khaled may help) | `DictAdd.fs` | `addWord`, `deleteWord` | 
| Update | Youssef | `DictUpdate.fs` | `updateWord` | 
| Search | Doha | `DictSearch.fs` | `search` | 
| Input / Output (save / load) | Jana | `DictIO.fs` | `defaultFilePath`, `loadFromFile`, `saveToFile` | 
| GUI + integration | GUI owner | `Gui.fs`, `Program.fs` | none (only calls the above) | 

> **Current repo state (`main`):** `Program.fs` currently holds `type Dictionary = Map<string, string>`, `defaultFilePath`, and a working `loadFromFile` implementation, plus a temporary console test (`printDictionary`). These will be split into `Types.fs` and `DictIO.fs` when setting up the module skeleton.

## 2. The type & data file

```
module Types

/// word -> definition
type Dictionary = Map<string, string>

```

### Starter data file (`dictionary.json`)

The project includes a pre-populated `dictionary.json` file (copied to the build output directory automatically) formatted as a flat JSON object (`"Word": "Definition"`):

```
{
  "Book": "Pages with words and pictures that you read.",
  "Cat": "A small furry animal that likes to sleep and chase mice."
}

```

Serialization and deserialization use `System.Text.Json` (already built into `.NET 10`, no extra NuGet packages required).

## 3. The signatures (the contract)

```
// DictAdd.fs
module DictAdd
val addWord    : word: string -> definition: string -> dict: Dictionary -> Result<Dictionary, string>
val deleteWord : word: string -> dict: Dictionary -> Result<Dictionary, string>

// DictUpdate.fs
module DictUpdate
val updateWord : word: string -> newDefinition: string -> dict: Dictionary -> Result<Dictionary, string>

// DictSearch.fs
module DictSearch
val search : query: string -> dict: Dictionary -> (string * string) list

// DictIO.fs
module DictIO
val defaultFilePath : string
val loadFromFile    : filePath: string -> Result<Dictionary, string>
val saveToFile      : filePath: string -> dict: Dictionary -> Result<unit, string>

```

(`val` is only notation here. Write them as normal `let` functions with the same parameter order.)

### Rules every function must follow

1. **Pure and immutable.** Take the current `Dictionary`, return a **new** one. Never mutate anything.

2. **No GUI code inside logic.** No `MessageBox`, no `printfn`, no WinForms references in `Dict*.fs`.

3. **Errors are values.** Return `Error "message"` instead of throwing, using the exact messages in section 5.

4. **Parameter order is fixed:** the dictionary is always the **last** parameter (so partial application and `|>` work nicely).

5. **Input validation:** the GUI **trims** inputs before calling you, but your functions must still reject empty/whitespace words (and empty definitions in `addWord` / `updateWord`).

6. **Case-insensitive key matching:** `Map<string, string>` in F# is case-sensitive by default, and `dictionary.json` stores words in Title Case (e.g. `"Book"`, `"Cat"`). To avoid duplicates like `"Book"` and `"book"`, compare existing keys case-insensitively (`String.Equals(k, word, StringComparison.OrdinalIgnoreCase)` or `ToLowerInvariant()`):

   * `addWord` rejects the word if a case-insensitive match already exists.

   * `deleteWord` and `updateWord` find and remove/replace the existing key regardless of input casing.

### Behavior details

| Function | Behavior | 
| ----- | ----- | 
| `addWord` | `Error` if word is empty, definition is empty, or word already exists (case-insensitive). Otherwise `Ok` with the word added. | 
| `deleteWord` | `Error` if word is empty or does not exist (case-insensitive). Otherwise `Ok` with the matching key removed. | 
| `updateWord` | `Error` if word is empty, new definition is empty, or word does not exist (case-insensitive). Otherwise `Ok` with the definition replaced for the matching key. | 
| `search` | Case-insensitive (`ToLowerInvariant()` on both sides). Matches exact word or partial keyword in the word. An empty or whitespace query returns **all** entries. Result is sorted by word. Never throws. | 
| `defaultFilePath` | Constant string `"dictionary.json"`. | 
| `loadFromFile` | Already implemented in `Program.fs` (move to `DictIO.fs`). Reads JSON from `filePath` via `System.Text.Json`. Returns `Ok dict` (or `Ok Map.empty` if null), or `Error` if the file is missing or invalid JSON. Never throws. | 
| `saveToFile` | Serializes `dict` to indented JSON via `System.Text.Json` (`JsonSerializerOptions(WriteIndented = true)`) and writes it to `filePath`. Returns `Ok ()` on success, or `Error` on I/O failure. Never throws. | 

## 4. How the GUI works (so you know what calls you)

* The GUI keeps the current dictionary in **one place only**: a single `ref` cell in `Gui.fs`.

* On startup, the GUI calls `DictIO.loadFromFile DictIO.defaultFilePath`:

  * `Ok loadedMap` -> store `loadedMap` and populate the list.

  * `Error msg` -> start with `Map.empty` and show `msg` in the status label.

* After every operation it pattern-matches on the `Result`:

  * `Ok newMap` -> store `newMap`, refresh the list, show a short status message.

  * `Error msg` -> show `msg` in a `MessageBox`.

* Logic code never touches the GUI, and the GUI never edits the `Map` directly.

* `Program.fs` must include `[<STAThread>]` and `[<EntryPoint>]` to launch the Windows Forms application.

### Worked example (startup + Add button): copy this style for the others

```
open System
open System.Windows.Forms
open Types

// The ONLY place that holds the current dictionary
let dictionary : Dictionary ref = ref Map.empty

// Rebuilds the list from the current dictionary
let refreshList () =
    listBox.Items.Clear()
    for KeyValue(w, d) in dictionary.Value do
        listBox.Items.Add(sprintf "%s : %s" w d) |> ignore

// Load starter dictionary on startup
match DictIO.loadFromFile DictIO.defaultFilePath with
| Ok loaded ->
    dictionary.Value <- loaded
    refreshList ()
    statusLabel.Text <- sprintf "Loaded %d words" loaded.Count
| Error msg ->
    statusLabel.Text <- msg

addButton.Click.Add(fun _ ->
    let word = wordBox.Text.Trim()
    let definition = definitionBox.Text.Trim()

    match DictAdd.addWord word definition dictionary.Value with
    | Ok newMap ->
        dictionary.Value <- newMap
        refreshList ()
        statusLabel.Text <- "Word added"
    | Error msg ->
        MessageBox.Show(msg, "Error") |> ignore)

```

The Delete, Update, Search, Save, and Load handlers follow the same pattern: read inputs, call your function, match on the result, refresh.

## 5. Error message conventions

Use these exact strings so the GUI and the team stay consistent.

| Situation | Message | 
| ----- | ----- | 
| Empty word | `"Word cannot be empty"` | 
| Empty definition (`addWord` / `updateWord`) | `"Definition cannot be empty"` | 
| Add: word already exists | `"Word already exists"` | 
| Delete / Update: word not found | `"Word not found"` | 
| Load: file not found | `$"File '{filePath}' was not found."` | 
| Load: read / JSON error | `$"Could not load file: {ex.Message}"` | 
| Save: write / I/O error | `$"Could not save file: {ex.Message}"` | 

## 6. Project settings & compile order in `Pl3-Project.fsproj`

Because the current `main` branch is configured as a console app (`net10.0`, `Exe`), the GUI branch must update `Pl3-Project.fsproj` to enable Windows Forms while keeping `dictionary.json` copied to the output folder.

F# compiles files **in the exact order listed**. Logic files must come before the GUI:

```
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <RootNamespace>Pl3_Project</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <Content Include="dictionary.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </Content>
    <Compile Include="Types.fs"/>
    <Compile Include="DictAdd.fs"/>
    <Compile Include="DictUpdate.fs"/>
    <Compile Include="DictSearch.fs"/>
    <Compile Include="DictIO.fs"/>
    <Compile Include="Gui.fs"/>
    <Compile Include="Program.fs"/>
  </ItemGroup>

</Project>

```

If you add a new file, place it in the right order and mention it in your PR description.

## 7. Replacing a stub with the real function

The GUI branch (`feature/gui`) contains **stubs**: functions with the correct signature and placeholder bodies, for example:

```
module DictAdd
open Types

let addWord (word: string) (definition: string) (dict: Dictionary) : Result<Dictionary, string> =
    Error "Not implemented yet (Ahmed Mostafa)"

```

To deliver your part:

1. Pull the latest `main`.

2. Create your branch: `feature/<your-part>` (e.g. `feature/search`).

3. Open **your** module file and replace the stub body with the real implementation. **Keep the module name, function names, and signature exactly the same.**

4. Run `dotnet build` and test your function with a few cases: normal, empty input, not found, different casing (e.g. `"book"` vs `"Book"`).

5. Make small commits with clear messages, push, and open a Pull Request.

6. The leader reviews and merges.

Because each person edits a different file, merge conflicts should be rare.

## 8. Timeline

1. The leader confirms the type and signatures (this file) and moves `Dictionary` to `Types.fs` / `loadFromFile` to `DictIO.fs` (or the GUI owner sets up the full skeleton on `feature/gui`).

2. The GUI owner updates `Pl3-Project.fsproj` for WinForms and builds the skeleton with stubs on `feature/gui`.

3. Teammates implement their functions in their own branches and open PRs.

4. After the PRs are merged, the GUI owner pulls, connects everything, tests the full flow, and opens the final PR.

5. **All contributions must be on GitHub at least 5 days before the project discussion date.**

## 9. Quick checklist before opening your PR

* \[ \] Signature matches section 3 exactly.

* \[ \] No GUI code, no `printfn`, and no mutation inside `Dict*.fs`.

* \[ \] Error messages match section 5.

* \[ \] Case-insensitive matching works against Title Case entries in `dictionary.json`.

* \[ \] `dotnet build` passes with no warnings from my code.

* \[ \] I tested normal, empty, not-found, and different-casing cases.

* \[ \] I added short comments (I must explain my code in the discussion).

* \[ \] I did not reformat or change anyone else's code.