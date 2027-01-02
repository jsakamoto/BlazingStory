# Format of the preview URL

The manager window shows a story in a preview frame (an iframe), and passes the arguments and the global arguments of
the story in the URL of that frame. This document explains the format of that URL, and why `UriParameterKit.GetUri` in
BlazingStory.ToolKit does not escape some characters. Read it before you change `UriParameterKit`.

## The format

```
./iframe.html?viewMode=story&id=examples-button--primary&args=Flag:True;Width:640&globals=backgrounds.grid:true
```

`args` and `globals` each have several key-value pairs in one query parameter. A `:` is between a key and its value, and
a `;` is between two pairs. Storybook uses the same form in its
[`args` parameter](https://storybook.js.org/docs/writing-stories/args#setting-args-through-the-url), so these two
characters stay as they are, without escaping.

## How the URL is made

1. `UriParameterKit.EncodeKeyValues` escapes each key and each value with `Uri.EscapeDataString`. Then it joins them
   with `:` and `;`. So a `;` inside a value becomes `%3B`, and does not look like the end of a pair.
2. `UriParameterKit.GetUri` puts the query parameters together. It uses `Uri.EscapeUriString`, which keeps the reserved
   characters of a URL, such as `:` and `;`. It escapes the `%` of step 1 again, so a `;` inside a value is `%253B` in
   the URL.

The preview frame does the same two steps in the other direction. It reads the query string, and then calls
`UriParameterKit.DecodeKeyValues`.

## Do not replace Uri.EscapeUriString

`Uri.EscapeUriString` is obsolete in .NET, and a review often suggests `Uri.EscapeDataString` instead. That method also
escapes `:` and `;`, so the URL would become `args=Flag%3ATrue%3BWidth%3A640`.

## Take care when you call GetUri

`GetUri` also keeps `&`, `=`, `#`, and `+`. If a value has one of them, the URL means something else. For example, the
value `A&B` of `title` becomes `title=A&B`, and the reader gets only `A`.

This does not happen in the preview URL. `EncodeKeyValues` has already escaped the values of `args` and `globals`, and
the ID of a story has no such characters.

When you call `GetUri` with another value, escape the value first with `Uri.EscapeDataString`. `GetUri` then escapes its
`%` again, so the reader has to unescape the value once more after it reads the query string.
