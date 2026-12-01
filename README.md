# N-Documents

N-Documents is an EXILED plugin for SCP: Secret Laboratory roleplay servers. Players can create multiple original characters and general-purpose RP documents, turn them into transferable physical files, and read a clean dossier overlay by holding the item.

## In-game examples

### General RP document

![General RP document displayed in-game](assets/screenshots/general-document.jpg)

### SCP archive file

![SCP archive file displayed in-game](assets/screenshots/scp-archive.jpg)

### Character file

![Character identity file displayed in-game](assets/screenshots/character-file.jpg)

## Features

- Guided character creation with name, age, pronouns, occupation, appearance, personality, backstory, and notes
- Multiple characters per Steam account, numbered for quick access
- Edit, select, list, retrieve, and delete saved characters
- General RP documents with title, type, issuer, body, and notes
- Physical `Foundation File` represented by a blank, permissionless keycard
- The full formatted file is shown to whoever holds it
- Persistent records stored by Steam user ID
- Remote Admin tools for listing or removing another online player's records
- A built-in Foundation archive covering contained subjects, anomalous objects, site anomalies, and restricted records
- Short SCP files that can be spawned and handed to other players
- Extra SCP files can be added or overridden from the EXILED config

## Requirements

- [EXILED 9.15.3](https://github.com/ExMod-Team/EXILED/releases) (the version used to build and test 2.2.1)

## Quick installation

1. Install EXILED using its [official installation guide](https://github.com/ExMod-Team/EXILED/blob/master/.github/documentation/README.md#installation).
2. Download `N-Documents.dll` from this repository's [latest release](https://github.com/Pyxasis/N-Documents/releases/latest).
3. Stop the SCP:SL server.
4. Copy the DLL to the EXILED plugins folder:
   - Windows: `%AppData%\EXILED\Plugins`
   - Linux: `~/.config/EXILED/Plugins`
5. Start the server and confirm that `N-Documents v2.2.1` appears in the EXILED load log.

No dependency DLLs need to be copied beside N-Documents after EXILED is installed.

## Player commands

Commands are entered in the client console (open it with the backtick/tilde key).

| Command | Purpose |
| --- | --- |
| `.createoc` | Start the guided eight-question character creator |
| `.createoc <answer>` | Answer the current question |
| `.createoc cancel` | Cancel the current draft |
| `.oclist` | List your saved characters and their numbers |
| `.ocfile 1` | Receive and equip character 1's Foundation File |
| `.ocselect 1` | Set character 1 as the default for `.ocfile` |
| `.ocedit 1` | Edit character 1; answer `keep` to preserve a field |
| `.ocremove 1 confirm` | Permanently delete character 1 |
| `.createdoc` | Start the guided general-document creator |
| `.doclist` | List your general documents |
| `.docfile 1` | Receive general document 1 |
| `.docedit 1` | Edit general document 1 |
| `.docremove 1 confirm` | Permanently delete general document 1 |
| `.scplist` | List the built-in and custom SCP archive files |
| `.scpfile 173` | Spawn and equip the short SCP-173 archive file |

### Remote Admin archive retrieval

Admins with the native `PermissionsManagement` permission can retrieve saved files through the archive list:

| Command | What it does |
| --- | --- |
| `ocadmin listall` | Lists every saved owner as a numbered entry |
| `ocadmin list 1` | Lists character files and RP documents for owner 1 |
| `ocadmin getoc 1 2 3` | Gives owner 1's character file 2 to connected player 3 |
| `ocadmin getdoc 1 2 3` | Gives owner 1's RP document 2 to connected player 3 |

The owner number comes from `ocadmin listall`; the recipient must be connected so the physical card can be placed in their inventory.

SCP files accept the number with or without the prefix, so `.scpfile 173` and `.scpfile SCP-173` both work. The file is a blank keycard with no door permissions. Whoever holds it can read it.

Existing removal commands also use the owner number from `ocadmin listall`:

```text
ocadmin removeoc <owner number> <record number> confirm
ocadmin removedoc <owner number> <record number> confirm
```

## Data and configuration

Character and document records are stored outside the plugin DLL:

```text
Windows: %AppData%\EXILED\Configs\N-Documents
Linux:   ~/.config/EXILED/Configs/N-Documents
```

EXILED generates the plugin configuration in the server port's YAML configuration. Available settings:

```yaml
n_documents:
  is_enabled: true
  debug: false
  dossier_display_seconds: 3600
  custom_scp_documents:
  - is_enabled: false
    id: '999'
    title: SCP-999
    category: SAFE // HUMANOID ANOMALY
    issued_by: SITE-02 RESEARCH DIVISION
    body: Write a short summary here.
    notes: Write a short handling note here.
```

### Adding an SCP file

Copy the example under `custom_scp_documents`, change its fields, and set `is_enabled` to `true`. Keep `body` and `notes` short so the document stays readable in-game.

```yaml
  custom_scp_documents:
  - is_enabled: true
    id: '999'
    title: SCP-999
    category: SAFE // HUMANOID ANOMALY
    issued_by: SITE-02 RESEARCH DIVISION
    body: A friendly gelatinous entity that improves morale through direct contact.
    notes: Interaction is allowed under staff supervision.
```

Restart the server or reload the plugin after editing the config. The new document will appear in `.scplist` and can be spawned with `.scpfile 999`. Reusing a built-in ID replaces that built-in file with the configured version.

Back up the `N-Documents` data directory before moving or reinstalling a server. Updating the DLL does not erase saved files.

## Support

When reporting a problem, include the N-Documents version, EXILED version, SCP:SL server version, and the relevant EXILED error log. Do not include player IP addresses, authentication tokens, or other private server data.
