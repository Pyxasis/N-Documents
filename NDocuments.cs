using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security;
using System.Text;
using CommandSystem;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.API.Features.Items;
using Exiled.API.Features.Items.Keycards;
using Exiled.API.Interfaces;
using Exiled.Events.EventArgs.Player;
using Exiled.Events.Features;
using UnityEngine;

[assembly: AssemblyTitle("N-Documents")]
[assembly: AssemblyDescription("Character identities and physical roleplay documents for SCP:SL")]
[assembly: AssemblyCompany("Pyxasis")]
[assembly: AssemblyProduct("N-Documents")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]

namespace NDocuments
{
    public sealed class CustomScpDocumentConfig
    {
        public bool IsEnabled { get; set; }
        public string Id { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public string IssuedBy { get; set; }
        public string Body { get; set; }
        public string Notes { get; set; }
    }

    public sealed class Config : IConfig
    {
        public bool IsEnabled { get; set; }
        public bool Debug { get; set; }
        public float DossierDisplaySeconds { get; set; }
        public List<CustomScpDocumentConfig> CustomScpDocuments { get; set; }

        public Config()
        {
            IsEnabled = true;
            Debug = false;
            DossierDisplaySeconds = 3600f;
            CustomScpDocuments = new List<CustomScpDocumentConfig>
            {
                new CustomScpDocumentConfig
                {
                    IsEnabled = false,
                    Id = "999",
                    Title = "SCP-999",
                    Category = "SAFE ENTITY",
                    IssuedBy = "SITE-02 RESEARCH DIVISION",
                    Body = "Write a short summary here.",
                    Notes = "Write a short handling note here.",
                },
            };
        }
    }

    public sealed class CharacterRecord
    {
        public string RecordId;
        public string OwnerId;
        public string FullName;
        public string Age;
        public string Pronouns;
        public string Occupation;
        public string Appearance;
        public string Personality;
        public string Backstory;
        public string Notes;
        public DateTime UpdatedUtc;
    }

    internal sealed class CharacterDraft
    {
        public int Step;
        public string RecordId;
        public readonly string[] Values = new string[8];
    }

    internal sealed class DossierReference
    {
        public string Kind;
        public string OwnerId;
        public string RecordId;
    }

    public sealed partial class NDocumentsPlugin : Plugin<Config>
    {
        internal static NDocumentsPlugin Instance;
        internal readonly Dictionary<string, CharacterDraft> Drafts = new Dictionary<string, CharacterDraft>();
        internal readonly Dictionary<string, CharacterDraft> EditDrafts = new Dictionary<string, CharacterDraft>();
        internal readonly Dictionary<ushort, DossierReference> Dossiers = new Dictionary<ushort, DossierReference>();
        internal string RecordsPath;
        internal string DocumentsPath;
        private CustomEventHandler<ChangedItemEventArgs> changedItemHandler;

        public override string Name { get { return "N-Documents"; } }
        public override string Author { get { return "Pyxasis"; } }
        public override Version Version { get { return new Version(2, 1, 0); } }

        public override void OnEnabled()
        {
            Instance = this;
            RecordsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "EXILED", "Configs", "N-Documents", "Characters");
            DocumentsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "EXILED", "Configs", "N-Documents", "Documents");
            Directory.CreateDirectory(RecordsPath);
            Directory.CreateDirectory(DocumentsPath);
            ReloadCustomScpFiles();
            changedItemHandler = new CustomEventHandler<ChangedItemEventArgs>(OnChangedItem);
            Exiled.Events.Handlers.Player.ChangedItem += changedItemHandler;
            base.OnEnabled();
            Log.Info("N-Documents loaded. Character, RP, and SCP archive documents are available.");
        }

        public override void OnDisabled()
        {
            Exiled.Events.Handlers.Player.ChangedItem -= changedItemHandler;
            changedItemHandler = null;
            Drafts.Clear();
            EditDrafts.Clear();
            DocumentDrafts.Clear();
            DocumentEditDrafts.Clear();
            Dossiers.Clear();
            CustomScpFiles.Clear();
            Instance = null;
            base.OnDisabled();
        }

        private void OnChangedItem(ChangedItemEventArgs ev)
        {
            if (ev == null || ev.Player == null)
                return;

            if (ev.Item == null || !Dossiers.ContainsKey(ev.Item.Serial))
            {
                if (ev.OldItem != null && Dossiers.ContainsKey(ev.OldItem.Serial))
                    ev.Player.ShowHint(string.Empty, 0.1f);
                return;
            }

            DossierReference dossier = Dossiers[ev.Item.Serial];
            if (dossier.Kind == "scp")
            {
                DocumentRecord archiveFile;
                if (!TryGetScpFile(dossier.RecordId, out archiveFile))
                    ev.Player.ShowHint("<color=#e57373>This archive file is unreadable.</color>", 5f);
                else
                    ev.Player.ShowHint(FormatDocument(archiveFile), Config.DossierDisplaySeconds);
                return;
            }

            if (dossier.Kind == "document")
            {
                DocumentRecord document;
                if (!TryLoadDocument(dossier.OwnerId, dossier.RecordId, out document))
                    ev.Player.ShowHint("<color=#e57373>This document is damaged or unreadable.</color>", 5f);
                else
                    ev.Player.ShowHint(FormatDocument(document), Config.DossierDisplaySeconds);
                return;
            }

            CharacterRecord record;
            if (!TryLoad(dossier.OwnerId, dossier.RecordId, out record))
            {
                ev.Player.ShowHint("<color=#e57373>This dossier is damaged or unreadable.</color>", 5f);
                return;
            }

            ev.Player.ShowHint(FormatDossier(record), Config.DossierDisplaySeconds);
        }

        internal CharacterRecord BuildRecord(string ownerId, CharacterDraft draft)
        {
            return new CharacterRecord
            {
                OwnerId = ownerId,
                RecordId = string.IsNullOrEmpty(draft.RecordId) ? Guid.NewGuid().ToString("N") : draft.RecordId,
                FullName = draft.Values[0],
                Age = draft.Values[1],
                Pronouns = draft.Values[2],
                Occupation = draft.Values[3],
                Appearance = draft.Values[4],
                Personality = draft.Values[5],
                Backstory = draft.Values[6],
                Notes = draft.Values[7],
                UpdatedUtc = DateTime.UtcNow,
            };
        }

        internal void Save(CharacterRecord record)
        {
            if (string.IsNullOrEmpty(record.RecordId))
                record.RecordId = Guid.NewGuid().ToString("N");

            string[] values =
            {
                record.RecordId, record.OwnerId, record.FullName, record.Age, record.Pronouns,
                record.Occupation, record.Appearance, record.Personality,
                record.Backstory, record.Notes, record.UpdatedUtc.ToString("o"),
            };

            StringBuilder data = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
                data.AppendLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(values[i] ?? string.Empty)));

            string ownerDirectory = GetOwnerDirectory(record.OwnerId);
            Directory.CreateDirectory(ownerDirectory);
            File.WriteAllText(Path.Combine(ownerDirectory, record.RecordId + ".oc"), data.ToString(), Encoding.UTF8);
        }

        internal bool TryLoad(string ownerId, out CharacterRecord record)
        {
            record = null;
            List<CharacterRecord> records = GetAll(ownerId);
            if (records.Count == 0)
                return false;

            string activePath = Path.Combine(GetOwnerDirectory(ownerId), "active.txt");
            string activeId = File.Exists(activePath) ? File.ReadAllText(activePath).Trim() : string.Empty;
            for (int i = 0; i < records.Count; i++)
            {
                if (records[i].RecordId == activeId)
                {
                    record = records[i];
                    return true;
                }
            }

            record = records[0];
            SetActive(ownerId, record.RecordId);
            return true;
        }

        internal bool TryLoad(string ownerId, string recordId, out CharacterRecord record)
        {
            EnsureMigrated(ownerId);
            return TryLoadFile(Path.Combine(GetOwnerDirectory(ownerId), recordId + ".oc"), out record);
        }

        internal List<CharacterRecord> GetAll(string ownerId)
        {
            EnsureMigrated(ownerId);
            List<CharacterRecord> records = new List<CharacterRecord>();
            string directory = GetOwnerDirectory(ownerId);
            if (!Directory.Exists(directory))
                return records;

            string[] files = Directory.GetFiles(directory, "*.oc");
            for (int i = 0; i < files.Length; i++)
            {
                CharacterRecord record;
                if (TryLoadFile(files[i], out record))
                    records.Add(record);
            }

            records.Sort(delegate(CharacterRecord left, CharacterRecord right)
            {
                return right.UpdatedUtc.CompareTo(left.UpdatedUtc);
            });
            return records;
        }

        internal CharacterRecord Resolve(string ownerId, string selector)
        {
            List<CharacterRecord> records = GetAll(ownerId);
            int index;
            if (int.TryParse(selector, out index) && index > 0 && index <= records.Count)
                return records[index - 1];

            for (int i = 0; i < records.Count; i++)
            {
                if (records[i].FullName.Equals(selector, StringComparison.OrdinalIgnoreCase))
                    return records[i];
            }

            return null;
        }

        internal void SetActive(string ownerId, string recordId)
        {
            string directory = GetOwnerDirectory(ownerId);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "active.txt"), recordId ?? string.Empty, Encoding.UTF8);
        }

        internal bool Remove(string ownerId, string recordId)
        {
            string path = Path.Combine(GetOwnerDirectory(ownerId), recordId + ".oc");
            if (!File.Exists(path))
                return false;
            File.Delete(path);

            List<CharacterRecord> remaining = GetAll(ownerId);
            SetActive(ownerId, remaining.Count > 0 ? remaining[0].RecordId : string.Empty);
            return true;
        }

        private bool TryLoadFile(string path, out CharacterRecord record)
        {
            record = null;
            if (!File.Exists(path))
                return false;

            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length < 11)
                    return false;
                string[] value = new string[11];
                for (int i = 0; i < value.Length; i++)
                    value[i] = Encoding.UTF8.GetString(Convert.FromBase64String(lines[i]));

                DateTime updated;
                if (!DateTime.TryParse(value[10], null, System.Globalization.DateTimeStyles.RoundtripKind, out updated))
                    updated = DateTime.UtcNow;

                record = new CharacterRecord
                {
                    RecordId = value[0], OwnerId = value[1], FullName = value[2], Age = value[3],
                    Pronouns = value[4], Occupation = value[5], Appearance = value[6],
                    Personality = value[7], Backstory = value[8], Notes = value[9], UpdatedUtc = updated,
                };
                return true;
            }
            catch (Exception exception)
            {
                Log.Error("Could not read character record: " + exception);
                return false;
            }
        }

        private void EnsureMigrated(string ownerId)
        {
            string directory = GetOwnerDirectory(ownerId);
            if (Directory.Exists(directory) && Directory.GetFiles(directory, "*.oc").Length > 0)
                return;

            string legacyPath = Path.Combine(RecordsPath, GetOwnerKey(ownerId) + ".oc");
            if (!File.Exists(legacyPath))
            {
                string oldRoot = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "EXILED", "Configs", "RPIdentity", "Characters");
                legacyPath = Path.Combine(oldRoot, GetOwnerKey(ownerId) + ".oc");
            }
            if (!File.Exists(legacyPath))
                return;

            try
            {
                string[] lines = File.ReadAllLines(legacyPath, Encoding.UTF8);
                if (lines.Length < 9)
                    return;
                string[] value = new string[9];
                for (int i = 0; i < value.Length; i++)
                    value[i] = Encoding.UTF8.GetString(Convert.FromBase64String(lines[i]));
                DateTime updated;
                if (!DateTime.TryParse(value[8], null, System.Globalization.DateTimeStyles.RoundtripKind, out updated))
                    updated = DateTime.UtcNow;
                CharacterRecord record = new CharacterRecord
                {
                    RecordId = Guid.NewGuid().ToString("N"), OwnerId = value[0], FullName = value[1],
                    Age = value[2], Pronouns = value[3], Occupation = value[4], Appearance = value[5],
                    Personality = value[6], Backstory = value[7], Notes = string.Empty, UpdatedUtc = updated,
                };
                Save(record);
                SetActive(ownerId, record.RecordId);
            }
            catch (Exception exception)
            {
                Log.Error("Could not migrate legacy character record: " + exception);
            }
        }

        private string GetOwnerKey(string ownerId)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(ownerId ?? "unknown");
            return BitConverter.ToString(bytes).Replace("-", string.Empty);
        }

        private string GetOwnerDirectory(string ownerId)
        {
            return Path.Combine(RecordsPath, GetOwnerKey(ownerId));
        }

        internal string FormatDossier(CharacterRecord record)
        {
            return
                "<align=center><line-height=88%>" +
                "<size=26><color=#e6d4a7><b>FOUNDATION FILE</b></color></size>\n" +
                "<size=11><color=#98a5ad>PERSONNEL IDENTITY DOSSIER  /  SITE-02 ARCHIVES</color></size>\n" +
                "<color=#c9ad72>------------------------------</color>\n\n" +
                Field("FULL NAME", record.FullName) + "      " + Field("AGE", record.Age) + "\n" +
                Field("PRONOUNS", record.Pronouns) + "      " + Field("POSITION", record.Occupation) + "\n\n" +
                Section("PHYSICAL DESCRIPTION", record.Appearance) + "\n\n" +
                Section("PERSONALITY PROFILE", record.Personality) + "\n\n" +
                Section("BACKGROUND", record.Backstory) + "\n\n" +
                Section("NOTES", string.IsNullOrEmpty(record.Notes) ? "None recorded." : record.Notes) + "\n\n" +
                "<color=#c9ad72>------------------------------</color>\n" +
                "<size=10><color=#7f8b92>AUTHORIZED PERSONNEL RECORD  /  COPY FOLLOWS HOLDER</color></size>" +
                "</line-height></align>";
        }

        private static string Field(string label, string value)
        {
            return "<size=12><color=#8fa7b3><b>" + label + "</b></color></size> <size=16><color=#f1f3f4>" + Clean(value) + "</color></size>";
        }

        private static string Section(string label, string value)
        {
            return "<size=12><color=#8fa7b3><b>" + label + "</b></color></size>\n<size=14><color=#e5e8ea>" + Clean(value) + "</color></size>";
        }

        private static string Clean(string value)
        {
            string escaped = SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;
            return escaped.Replace("\n", " ").Replace("\r", " ");
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class CreateOcCommand : ICommand
    {
        internal static readonly string[] Labels =
        {
            "full name", "age", "pronouns", "role or occupation",
            "physical appearance", "personality", "background / backstory",
            "notes or additional information",
        };

        public string Command { get { return "createoc"; } }
        public string[] Aliases { get { return new[] { "makeoc" }; } }
        public string Description { get { return "Creates an additional RP character identity."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance;
            Player player = Player.Get(sender);
            if (plugin == null || player == null)
            {
                response = "This command can only be used by a connected player.";
                return false;
            }

            string answer = JoinArguments(arguments).Trim();
            CharacterDraft draft;
            if (answer.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            {
                plugin.Drafts.Remove(player.UserId);
                response = "Character creation cancelled.";
                return true;
            }

            if (!plugin.Drafts.TryGetValue(player.UserId, out draft))
            {
                draft = new CharacterDraft();
                plugin.Drafts[player.UserId] = draft;
                response = "Character creator started (1/8). Enter your " + Labels[0] + ":\n.createoc <answer>\nUse .createoc cancel at any time.";
                return true;
            }

            if (string.IsNullOrWhiteSpace(answer))
            {
                response = "Step " + (draft.Step + 1) + "/8: enter your " + Labels[draft.Step] + ".";
                return false;
            }

            int maxLength = draft.Step >= 4 ? 220 : 60;
            if (answer.Length > maxLength)
            {
                response = "That answer is too long. Maximum: " + maxLength + " characters.";
                return false;
            }

            draft.Values[draft.Step] = answer;
            draft.Step++;
            if (draft.Step < Labels.Length)
            {
                response = "Saved. Step " + (draft.Step + 1) + "/8: enter your " + Labels[draft.Step] + ":\n.createoc <answer>";
                return true;
            }

            CharacterRecord record = plugin.BuildRecord(player.UserId, draft);
            plugin.Save(record);
            plugin.SetActive(player.UserId, record.RecordId);
            plugin.Drafts.Remove(player.UserId);
            response = "Character sheet saved for " + record.FullName + ". Use .ocfile to receive the dossier item.";
            return true;
        }

        internal static string JoinArguments(ArraySegment<string> arguments)
        {
            if (arguments.Array == null || arguments.Count == 0)
                return string.Empty;
            return string.Join(" ", arguments.Array, arguments.Offset, arguments.Count);
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class OcListCommand : ICommand
    {
        public string Command { get { return "oclist"; } }
        public string[] Aliases { get { return new[] { "characters", "ocs" }; } }
        public string Description { get { return "Lists your saved RP characters."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance;
            Player player = Player.Get(sender);
            if (plugin == null || player == null)
            {
                response = "This command can only be used by a connected player.";
                return false;
            }

            response = BuildList(plugin, player.UserId);
            return true;
        }

        internal static string BuildList(NDocumentsPlugin plugin, string ownerId)
        {
            List<CharacterRecord> records = plugin.GetAll(ownerId);
            if (records.Count == 0)
                return "No characters saved. Use .createoc to create one.";

            CharacterRecord active;
            plugin.TryLoad(ownerId, out active);
            StringBuilder result = new StringBuilder("Saved characters:\n");
            for (int i = 0; i < records.Count; i++)
            {
                bool selected = active != null && active.RecordId == records[i].RecordId;
                result.Append(i + 1).Append(". ").Append(records[i].FullName);
                if (selected)
                    result.Append(" [ACTIVE]");
                result.AppendLine();
            }
            result.Append("Use .ocfile <number>, .ocselect <number>, .ocedit <number>, or .ocremove <number> confirm.");
            return result.ToString();
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class OcSelectCommand : ICommand
    {
        public string Command { get { return "ocselect"; } }
        public string[] Aliases { get { return new[] { "selectoc" }; } }
        public string Description { get { return "Selects your active RP character."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance;
            Player player = Player.Get(sender);
            string selector = CreateOcCommand.JoinArguments(arguments).Trim();
            if (plugin == null || player == null)
            {
                response = "This command can only be used by a connected player.";
                return false;
            }
            CharacterRecord record = plugin.Resolve(player.UserId, selector);
            if (record == null)
            {
                response = "Character not found. Use .oclist for the numbered list.";
                return false;
            }
            plugin.SetActive(player.UserId, record.RecordId);
            response = record.FullName + " is now your active character.";
            return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class OcEditCommand : ICommand
    {
        public string Command { get { return "ocedit"; } }
        public string[] Aliases { get { return new[] { "editoc" }; } }
        public string Description { get { return "Edits one of your saved RP characters."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance;
            Player player = Player.Get(sender);
            if (plugin == null || player == null)
            {
                response = "This command can only be used by a connected player.";
                return false;
            }

            string answer = CreateOcCommand.JoinArguments(arguments).Trim();
            CharacterDraft draft;
            if (!plugin.EditDrafts.TryGetValue(player.UserId, out draft))
            {
                CharacterRecord record = plugin.Resolve(player.UserId, answer);
                if (record == null)
                {
                    response = "Usage: .ocedit <number or exact name>. Use .oclist first.";
                    return false;
                }
                draft = new CharacterDraft { RecordId = record.RecordId };
                draft.Values[0] = record.FullName;
                draft.Values[1] = record.Age;
                draft.Values[2] = record.Pronouns;
                draft.Values[3] = record.Occupation;
                draft.Values[4] = record.Appearance;
                draft.Values[5] = record.Personality;
                draft.Values[6] = record.Backstory;
                draft.Values[7] = record.Notes;
                plugin.EditDrafts[player.UserId] = draft;
                response = "Editing " + record.FullName + " (1/8): " + CreateOcCommand.Labels[0] +
                    "\nCurrent: " + draft.Values[0] + "\n.ocedit <new answer> or .ocedit keep";
                return true;
            }

            if (answer.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            {
                plugin.EditDrafts.Remove(player.UserId);
                response = "Character editing cancelled.";
                return true;
            }
            if (string.IsNullOrWhiteSpace(answer))
            {
                response = "Step " + (draft.Step + 1) + "/8: " + CreateOcCommand.Labels[draft.Step] +
                    "\nCurrent: " + draft.Values[draft.Step] + "\nUse .ocedit keep to leave it unchanged.";
                return false;
            }
            if (!answer.Equals("keep", StringComparison.OrdinalIgnoreCase))
            {
                int maxLength = draft.Step >= 4 ? 220 : 60;
                if (answer.Length > maxLength)
                {
                    response = "That answer is too long. Maximum: " + maxLength + " characters.";
                    return false;
                }
                draft.Values[draft.Step] = answer;
            }

            draft.Step++;
            if (draft.Step < CreateOcCommand.Labels.Length)
            {
                response = "Step " + (draft.Step + 1) + "/8: " + CreateOcCommand.Labels[draft.Step] +
                    "\nCurrent: " + draft.Values[draft.Step] + "\n.ocedit <new answer> or .ocedit keep";
                return true;
            }

            CharacterRecord updated = plugin.BuildRecord(player.UserId, draft);
            plugin.Save(updated);
            plugin.SetActive(player.UserId, updated.RecordId);
            plugin.EditDrafts.Remove(player.UserId);
            response = "Updated " + updated.FullName + " and selected it as active.";
            return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class OcRemoveCommand : ICommand
    {
        public string Command { get { return "ocremove"; } }
        public string[] Aliases { get { return new[] { "removeoc", "deleteoc" }; } }
        public string Description { get { return "Deletes one of your saved RP characters."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance;
            Player player = Player.Get(sender);
            if (plugin == null || player == null)
            {
                response = "This command can only be used by a connected player.";
                return false;
            }
            string input = CreateOcCommand.JoinArguments(arguments).Trim();
            bool confirmed = input.EndsWith(" confirm", StringComparison.OrdinalIgnoreCase);
            string selector = confirmed ? input.Substring(0, input.Length - 8).Trim() : input;
            CharacterRecord record = plugin.Resolve(player.UserId, selector);
            if (record == null)
            {
                response = "Character not found. Use .oclist first.";
                return false;
            }
            if (!confirmed)
            {
                response = "Delete " + record.FullName + " permanently? Run .ocremove " + selector + " confirm";
                return false;
            }
            plugin.Remove(player.UserId, record.RecordId);
            response = "Deleted character: " + record.FullName + ".";
            return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class OcFileCommand : ICommand
    {
        public string Command { get { return "ocfile"; } }
        public string[] Aliases { get { return new[] { "dossier", "identityfile" }; } }
        public string Description { get { return "Issues a physical copy of your character dossier."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance;
            Player player = Player.Get(sender);
            if (plugin == null || player == null)
            {
                response = "This command can only be used by a connected player.";
                return false;
            }

            string selector = CreateOcCommand.JoinArguments(arguments).Trim();
            CharacterRecord record;
            if (string.IsNullOrEmpty(selector))
                plugin.TryLoad(player.UserId, out record);
            else
                record = plugin.Resolve(player.UserId, selector);
            if (record == null)
            {
                response = "Character not found. Run .oclist, then use .ocfile <number>.";
                return false;
            }

            Item dossier = player.AddItem(ItemType.KeycardCustomSite02);
            if (dossier == null)
            {
                response = "Your inventory could not accept the dossier.";
                return false;
            }

            Site02Keycard fileCard = dossier as Site02Keycard;
            if (fileCard != null)
            {
                fileCard.ItemName = "Foundation File";
                fileCard.Permissions = KeycardPermissions.None;
                fileCard.PermissionsColor = Color.clear;
                fileCard.Color = new Color32(238, 238, 230, 255);
                fileCard.NameTag = record.FullName;
                fileCard.Label = "FOUNDATION FILE";
                fileCard.LabelColor = new Color32(35, 43, 48, 255);
                fileCard.Wear = 0;
            }

            plugin.Dossiers[dossier.Serial] = new DossierReference
            {
                Kind = "character", OwnerId = player.UserId, RecordId = record.RecordId,
            };
            player.CurrentItem = dossier;
            response = "Identity dossier issued. Hold the document to read it; you may drop or hand it to another player.";
            return true;
        }
    }

    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public sealed class DocumentAdminCommand : ICommand
    {
        public string Command { get { return "ocadmin"; } }
        public string[] Aliases { get { return new[] { "documentsadmin", "docadmin" }; } }
        public string Description { get { return "Lists or removes another player's N-Documents records."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance;
            Player administrator = Player.Get(sender);
            if (plugin == null)
            {
                response = "N-Documents is not available.";
                return false;
            }
            if (administrator != null && (administrator.RemoteAdminPermissions & PlayerPermissions.PermissionsManagement) == 0)
            {
                response = "You need the native PermissionsManagement permission.";
                return false;
            }
            if (arguments.Array == null || arguments.Count < 2)
            {
                response = "Usage: ocadmin list <player> | removeoc <player> <number> confirm | removedoc <player> <number> confirm";
                return false;
            }

            string action = arguments.Array[arguments.Offset].ToLowerInvariant();
            Player target = Player.Get(arguments.Array[arguments.Offset + 1]);
            if (target == null)
            {
                response = "Target player must be online. Use their player ID or exact name.";
                return false;
            }
            if (action == "list")
            {
                response = "CHARACTERS\n" + OcListCommand.BuildList(plugin, target.UserId) +
                    "\n\nDOCUMENTS\n" + BuildAdminDocumentList(plugin, target.UserId);
                return true;
            }
            if ((action != "removeoc" && action != "removedoc") || arguments.Count < 4 ||
                !arguments.Array[arguments.Offset + 3].Equals("confirm", StringComparison.OrdinalIgnoreCase))
            {
                response = "Removal requires confirmation: ocadmin removeoc/removeDoc <player> <number> confirm";
                return false;
            }

            string selector = arguments.Array[arguments.Offset + 2];
            if (action == "removeoc")
            {
                CharacterRecord character = plugin.Resolve(target.UserId, selector);
                if (character == null) { response = "Character not found."; return false; }
                plugin.Remove(target.UserId, character.RecordId);
                response = "Removed " + target.Nickname + "'s character: " + character.FullName + ".";
                return true;
            }

            DocumentRecord document = plugin.ResolveDocument(target.UserId, selector);
            if (document == null) { response = "Document not found."; return false; }
            plugin.RemoveDocument(target.UserId, document.RecordId);
            response = "Removed " + target.Nickname + "'s document: " + document.Title + ".";
            return true;
        }

        private static string BuildAdminDocumentList(NDocumentsPlugin plugin, string ownerId)
        {
            List<DocumentRecord> records = plugin.GetAllDocuments(ownerId);
            if (records.Count == 0)
                return "No documents saved.";
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < records.Count; i++)
                text.Append(i + 1).Append(". ").Append(records[i].Title).AppendLine();
            return text.ToString();
        }
    }
}
