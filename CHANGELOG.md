# Changelog

## 2.3.0

- Added Remote Admin commands to list saved files and issue character files or RP documents.
- Added `ocadmin listall`, `ocadmin list`, `ocadmin getoc`, and `ocadmin getdoc`.

## 2.2.1

- Fixed quotation marks appearing as `&quot;` in character files and RP documents.
- Angle brackets are still sanitized so document text cannot inject formatting tags.

## 2.2.0

- Reworked SCP files to read like in-universe Foundation records.
- Removed game-facing labels such as playable, event, admin-spawn, and roleplay document.
- Replaced the document footers with Site-02 archival handling notices.
- Commands and document IDs are unchanged.

## 2.1.1

- Removed PowerShell. Shouldn't code while high as fuck - noted ;D
- Removed the helper build scripts entirely and added a normal C# project file.

## 2.1.0

- Added 27 short SCP archive files covering the normal roster, SCP items, environmental anomalies, event SCPs, and SCP-3114.
- Added `.scplist` to show the archive.
- Added `.scpfile <number>` to spawn a physical copy. Example: `.scpfile 173`.
- SCP files can be dropped, traded, and read by whoever is holding them.
- Server owners can add new files or replace built-in ones in the EXILED YAML config.

The archive text is deliberately brief so it stays readable during RP instead of filling the screen with a full wiki article.
