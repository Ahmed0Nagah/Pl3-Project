module DictIO

open System.IO
open System.Text.Json
open Types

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

// Stub: to be implemented by Jana
let saveToFile (filePath: string) (dict: Dictionary) : Result<unit, string> =
    Error "Not implemented yet (Jana)"
