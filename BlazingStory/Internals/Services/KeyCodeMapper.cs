using Toolbelt.Blazor.HotKeys2;

namespace BlazingStory.Internals.Services;

internal static class KeyCodeMapper
{
    public static string GetKeyTextFromCode(Code code)
    {
        var codeText = (string)code;
        return codeText switch
        {
            "Escape" => "ESC",
            "ArrowUp" => "↑",
            "ArrowRight" => "→",
            "ArrowDown" => "↓",
            "ArrowLeft" => "←",
            "Space" => " ",
            "Equal" => "=",
            "Minus" => "-",
            "Slash" => "/",
            "Semicolon" => ";",
            "Quote" => "'",
            "Comma" => ",",
            "Period" => ".",
            "Backquote" => "`",
            "Backslash" => "\\",
            "BracketLeft" => "[",
            "BracketRight" => "]",
            // "KeyA" and "Digit0" end with the character of the key. The name of any other key, such as "F12", is the code itself.
            ['K', 'e', 'y', _] or ['D', 'i', 'g', 'i', 't', _] => codeText[^1..],
            _ => codeText
        };
    }
}
