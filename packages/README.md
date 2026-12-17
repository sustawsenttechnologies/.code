# Community packages

This folder is the **community** source of `dotcode package`, the package manager of .code 18 Build Tools.
`dotcode package search`, `install` and `upgrade` read [`index.json`](index.json) from the main branch.

```powershell
dotcode package search json
dotcode package install jq
dotcode package list
dotcode package upgrade --all
```

## Adding a package

Anyone can add a package or a new version with a pull request:

1. Create the manifest. `dotcode package new` downloads the release once to record its SHA-256 and size:

   ```powershell
   dotcode package new Publisher.Tool --url https://example.com/tool-1.0.0-windows-x64.zip --version 1.0.0 `
       --bin tool.exe --description "What it does" --homepage https://example.com --license MIT `
       -o packages/manifests/p/Publisher.Tool.json
   ```

   Running it again with a newer `--version` and the same `-o` adds the version to the manifest.

2. Check it and update the index:

   ```powershell
   dotcode package validate packages/manifests
   dotcode package index packages/manifests -o packages/index.json --name community
   ```

3. Open a pull request with the manifest and `index.json`. The *Packages* workflow checks both.

## Manifest

| Field | Meaning |
|---|---|
| `id` | `Publisher.Name`; also the file name (`Publisher.Name.json`) |
| `name`, `publisher`, `description`, `homepage`, `license`, `tags` | What `search` and `show` display |
| `versions[].version` | The version number |
| `versions[].type` | `zip` (an archive with programs), `exe` (one program file), `code18` or `code` (a .code 18 program) |
| `versions[].url` | The official https download of the release |
| `versions[].sha256` | SHA-256 of the download; nothing is installed when it differs |
| `versions[].bin` | Commands to put on PATH: a path in the archive, a file name, or `name=path` |

Only link to official releases of the project, never to copies.
