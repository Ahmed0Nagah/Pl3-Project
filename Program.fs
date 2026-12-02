// For more information see https://aka.ms/fsharp-console-apps

open System.IO
open System.Text.Json

type Dictionary = Map<string, string>

let defaultFilePath = "dictionary.json"

let loadFromFile (filePath: string) : Result<Dictionary, string> =
    try
        if not (File.Exists(filePath)) then
            Error $"File '{filePath}' was not found."
        else
            let json = File.ReadAllText(filePath)
            let loaded = JsonSerializer.Deserialize<Dictionary>(json)
            if isNull (box loaded) then Ok Map.empty else Ok loaded
    with ex ->
        Error $"Could not load file: {ex.Message}"

let printDictionary (dict: Dictionary) =
    if dict.IsEmpty then
        printfn "The dictionary is currently empty."
    else
        printfn "\n--- Dictionary (%d words) ---" dict.Count
        dict |> Map.iter (fun word definition ->
            printfn "• %s: %s" word definition
        )

loadFromFile defaultFilePath |> Result.iter printDictionary