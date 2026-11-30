using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Text;
using CommandSystem;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.API.Features.Items;
using Exiled.API.Features.Items.Keycards;
using UnityEngine;

namespace NDocuments
{
    public sealed class DocumentRecord
    {
        public string RecordId;
        public string OwnerId;
        public string Title;
        public string DocumentType;
        public string IssuedBy;
        public string Body;
        public string Notes;
        public DateTime UpdatedUtc;
    }

    internal sealed class DocumentDraft
    {
        public int Step;
        public string RecordId;
        public readonly string[] Values = new string[5];
    }

    public sealed partial class NDocumentsPlugin
    {
        internal readonly Dictionary<string, DocumentDraft> DocumentDrafts = new Dictionary<string, DocumentDraft>();
        internal readonly Dictionary<string, DocumentDraft> DocumentEditDrafts = new Dictionary<string, DocumentDraft>();

        internal DocumentRecord BuildDocument(string ownerId, DocumentDraft draft)
        {
            return new DocumentRecord
            {
                RecordId = string.IsNullOrEmpty(draft.RecordId) ? Guid.NewGuid().ToString("N") : draft.RecordId,
                OwnerId = ownerId,
                Title = draft.Values[0],
                DocumentType = draft.Values[1],
                IssuedBy = draft.Values[2],
                Body = draft.Values[3],
                Notes = draft.Values[4],
                UpdatedUtc = DateTime.UtcNow,
            };
        }

        internal void SaveDocument(DocumentRecord record)
        {
            string directory = GetDocumentOwnerDirectory(record.OwnerId);
            Directory.CreateDirectory(directory);
            string[] values =
            {
                record.RecordId, record.OwnerId, record.Title, record.DocumentType,
                record.IssuedBy, record.Body, record.Notes, record.UpdatedUtc.ToString("o"),
            };
            StringBuilder data = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
                data.AppendLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(values[i] ?? string.Empty)));
            File.WriteAllText(Path.Combine(directory, record.RecordId + ".doc"), data.ToString(), Encoding.UTF8);
        }

        internal bool TryLoadDocument(string ownerId, string recordId, out DocumentRecord record)
        {
            record = null;
            string path = Path.Combine(GetDocumentOwnerDirectory(ownerId), recordId + ".doc");
            if (!File.Exists(path))
                return false;
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length < 8)
                    return false;
                string[] value = new string[8];
                for (int i = 0; i < value.Length; i++)
                    value[i] = Encoding.UTF8.GetString(Convert.FromBase64String(lines[i]));
                DateTime updated;
                if (!DateTime.TryParse(value[7], null, System.Globalization.DateTimeStyles.RoundtripKind, out updated))
                    updated = DateTime.UtcNow;
                record = new DocumentRecord
                {
                    RecordId = value[0], OwnerId = value[1], Title = value[2], DocumentType = value[3],
                    IssuedBy = value[4], Body = value[5], Notes = value[6], UpdatedUtc = updated,
                };
                return true;
            }
            catch (Exception exception)
            {
                Log.Error("Could not read RP document: " + exception);
                return false;
            }
        }

        internal List<DocumentRecord> GetAllDocuments(string ownerId)
        {
            List<DocumentRecord> records = new List<DocumentRecord>();
            string directory = GetDocumentOwnerDirectory(ownerId);
            if (!Directory.Exists(directory))
                return records;
            string[] files = Directory.GetFiles(directory, "*.doc");
            for (int i = 0; i < files.Length; i++)
            {
                DocumentRecord record;
                string id = Path.GetFileNameWithoutExtension(files[i]);
                if (TryLoadDocument(ownerId, id, out record))
                    records.Add(record);
            }
            records.Sort(delegate(DocumentRecord left, DocumentRecord right)
            {
                return right.UpdatedUtc.CompareTo(left.UpdatedUtc);
            });
            return records;
        }

        internal DocumentRecord ResolveDocument(string ownerId, string selector)
        {
            List<DocumentRecord> records = GetAllDocuments(ownerId);
            int index;
            if (int.TryParse(selector, out index) && index > 0 && index <= records.Count)
                return records[index - 1];
            for (int i = 0; i < records.Count; i++)
                if (records[i].Title.Equals(selector, StringComparison.OrdinalIgnoreCase))
                    return records[i];
            return null;
        }

        internal bool RemoveDocument(string ownerId, string recordId)
        {
            string path = Path.Combine(GetDocumentOwnerDirectory(ownerId), recordId + ".doc");
            if (!File.Exists(path))
                return false;
            File.Delete(path);
            return true;
        }

        internal string FormatDocument(DocumentRecord record)
        {
            return "<align=center><line-height=90%>" +
                "<size=25><color=#e6d4a7><b>" + DocClean(record.Title) + "</b></color></size>\n" +
                "<size=11><color=#98a5ad>" + DocClean(record.DocumentType).ToUpperInvariant() + "  /  FOUNDATION RECORD</color></size>\n" +
                "<color=#c9ad72>------------------------------</color>\n\n" +
                "<size=12><color=#8fa7b3><b>ISSUED BY</b></color></size> <size=15><color=#f1f3f4>" + DocClean(record.IssuedBy) + "</color></size>\n\n" +
                "<size=14><color=#e5e8ea>" + DocClean(record.Body) + "</color></size>\n\n" +
                "<size=12><color=#8fa7b3><b>NOTES</b></color></size>\n" +
                "<size=13><color=#d7dcdf>" + DocClean(string.IsNullOrEmpty(record.Notes) ? "None recorded." : record.Notes) + "</color></size>\n\n" +
                "<color=#c9ad72>------------------------------</color>\n" +
                "<size=10><color=#7f8b92>ROLEPLAY DOCUMENT  /  COPY FOLLOWS HOLDER</color></size>" +
                "</line-height></align>";
        }

        private string GetDocumentOwnerDirectory(string ownerId)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(ownerId ?? "unknown");
            return Path.Combine(DocumentsPath, BitConverter.ToString(bytes).Replace("-", string.Empty));
        }

        private static string DocClean(string value)
        {
            string escaped = SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;
            return escaped.Replace("\n", " ").Replace("\r", " ");
        }
    }

    internal static class DocumentCommandTools
    {
        internal static readonly string[] Labels =
        {
            "document title", "document type (permit, report, contract, medical file, etc.)",
            "issuer or author", "main document text", "notes or additional information",
        };

        internal static string Join(ArraySegment<string> arguments)
        {
            if (arguments.Array == null || arguments.Count == 0)
                return string.Empty;
            return string.Join(" ", arguments.Array, arguments.Offset, arguments.Count).Trim();
        }

        internal static Item GivePhysicalDocument(NDocumentsPlugin plugin, Player player, DocumentRecord record)
        {
            Item item = player.AddItem(ItemType.KeycardCustomSite02);
            Site02Keycard card = item as Site02Keycard;
            if (card != null)
            {
                card.ItemName = record.Title;
                card.Permissions = KeycardPermissions.None;
                card.PermissionsColor = Color.clear;
                card.Color = new Color32(238, 238, 230, 255);
                card.NameTag = record.IssuedBy;
                card.Label = "RP DOCUMENT";
                card.LabelColor = new Color32(35, 43, 48, 255);
                card.Wear = 0;
            }
            if (item != null)
            {
                plugin.Dossiers[item.Serial] = new DossierReference
                {
                    Kind = "document", OwnerId = player.UserId, RecordId = record.RecordId,
                };
                player.CurrentItem = item;
            }
            return item;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class CreateDocumentCommand : ICommand
    {
        public string Command { get { return "createdoc"; } }
        public string[] Aliases { get { return new[] { "makedoc" }; } }
        public string Description { get { return "Creates a general RP document."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance;
            Player player = Player.Get(sender);
            if (plugin == null || player == null) { response = "Players only."; return false; }
            string answer = DocumentCommandTools.Join(arguments);
            DocumentDraft draft;
            if (answer.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            {
                plugin.DocumentDrafts.Remove(player.UserId); response = "Document creation cancelled."; return true;
            }
            if (!plugin.DocumentDrafts.TryGetValue(player.UserId, out draft))
            {
                draft = new DocumentDraft(); plugin.DocumentDrafts[player.UserId] = draft;
                response = "Document creator started (1/5): " + DocumentCommandTools.Labels[0] + "\n.createdoc <answer>"; return true;
            }
            if (string.IsNullOrWhiteSpace(answer)) { response = "Enter " + DocumentCommandTools.Labels[draft.Step] + "."; return false; }
            int max = draft.Step >= 3 ? 500 : 80;
            if (answer.Length > max) { response = "Maximum length: " + max + " characters."; return false; }
            draft.Values[draft.Step++] = answer;
            if (draft.Step < draft.Values.Length)
            {
                response = "Step " + (draft.Step + 1) + "/5: " + DocumentCommandTools.Labels[draft.Step] + "\n.createdoc <answer>"; return true;
            }
            DocumentRecord record = plugin.BuildDocument(player.UserId, draft);
            plugin.SaveDocument(record); plugin.DocumentDrafts.Remove(player.UserId);
            response = "Document saved: " + record.Title + ". Use .doclist and .docfile <number>."; return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class DocumentListCommand : ICommand
    {
        public string Command { get { return "doclist"; } }
        public string[] Aliases { get { return new[] { "documents" }; } }
        public string Description { get { return "Lists your general RP documents."; } }
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance; Player player = Player.Get(sender);
            if (plugin == null || player == null) { response = "Players only."; return false; }
            List<DocumentRecord> records = plugin.GetAllDocuments(player.UserId);
            if (records.Count == 0) { response = "No documents saved. Use .createdoc."; return true; }
            StringBuilder text = new StringBuilder("Saved RP documents:\n");
            for (int i = 0; i < records.Count; i++) text.Append(i + 1).Append(". ").Append(records[i].Title).Append(" [").Append(records[i].DocumentType).AppendLine("]");
            text.Append("Use .docfile <number>, .docedit <number>, or .docremove <number> confirm."); response = text.ToString(); return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class DocumentFileCommand : ICommand
    {
        public string Command { get { return "docfile"; } }
        public string[] Aliases { get { return new[] { "getdoc" }; } }
        public string Description { get { return "Issues a physical copy of an RP document."; } }
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance; Player player = Player.Get(sender);
            if (plugin == null || player == null) { response = "Players only."; return false; }
            DocumentRecord record = plugin.ResolveDocument(player.UserId, DocumentCommandTools.Join(arguments));
            if (record == null) { response = "Document not found. Use .doclist first."; return false; }
            if (DocumentCommandTools.GivePhysicalDocument(plugin, player, record) == null) { response = "Inventory could not accept the document."; return false; }
            response = "Issued document: " + record.Title + "."; return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class DocumentEditCommand : ICommand
    {
        public string Command { get { return "docedit"; } }
        public string[] Aliases { get { return new[] { "editdoc" }; } }
        public string Description { get { return "Edits a general RP document."; } }
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance; Player player = Player.Get(sender);
            if (plugin == null || player == null) { response = "Players only."; return false; }
            string answer = DocumentCommandTools.Join(arguments);
            DocumentDraft draft;
            if (!plugin.DocumentEditDrafts.TryGetValue(player.UserId, out draft))
            {
                DocumentRecord record = plugin.ResolveDocument(player.UserId, answer);
                if (record == null) { response = "Usage: .docedit <number or exact title>. Use .doclist first."; return false; }
                draft = new DocumentDraft { RecordId = record.RecordId };
                draft.Values[0] = record.Title; draft.Values[1] = record.DocumentType; draft.Values[2] = record.IssuedBy;
                draft.Values[3] = record.Body; draft.Values[4] = record.Notes;
                plugin.DocumentEditDrafts[player.UserId] = draft;
                response = "Editing " + record.Title + " (1/5): " + DocumentCommandTools.Labels[0] +
                    "\nCurrent: " + draft.Values[0] + "\n.docedit <new answer> or .docedit keep"; return true;
            }
            if (answer.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            { plugin.DocumentEditDrafts.Remove(player.UserId); response = "Document editing cancelled."; return true; }
            if (string.IsNullOrWhiteSpace(answer))
            { response = "Enter a new value or use .docedit keep."; return false; }
            if (!answer.Equals("keep", StringComparison.OrdinalIgnoreCase))
            {
                int max = draft.Step >= 3 ? 500 : 80;
                if (answer.Length > max) { response = "Maximum length: " + max + " characters."; return false; }
                draft.Values[draft.Step] = answer;
            }
            draft.Step++;
            if (draft.Step < draft.Values.Length)
            {
                response = "Step " + (draft.Step + 1) + "/5: " + DocumentCommandTools.Labels[draft.Step] +
                    "\nCurrent: " + draft.Values[draft.Step] + "\n.docedit <new answer> or .docedit keep"; return true;
            }
            DocumentRecord updated = plugin.BuildDocument(player.UserId, draft);
            plugin.SaveDocument(updated); plugin.DocumentEditDrafts.Remove(player.UserId);
            response = "Updated document: " + updated.Title + "."; return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class DocumentRemoveCommand : ICommand
    {
        public string Command { get { return "docremove"; } }
        public string[] Aliases { get { return new[] { "deletedoc" }; } }
        public string Description { get { return "Deletes a general RP document."; } }
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance; Player player = Player.Get(sender);
            if (plugin == null || player == null) { response = "Players only."; return false; }
            string input = DocumentCommandTools.Join(arguments); bool confirmed = input.EndsWith(" confirm", StringComparison.OrdinalIgnoreCase);
            string selector = confirmed ? input.Substring(0, input.Length - 8).Trim() : input;
            DocumentRecord record = plugin.ResolveDocument(player.UserId, selector);
            if (record == null) { response = "Document not found. Use .doclist first."; return false; }
            if (!confirmed) { response = "Delete " + record.Title + " permanently? Run .docremove " + selector + " confirm"; return false; }
            plugin.RemoveDocument(player.UserId, record.RecordId); response = "Deleted document: " + record.Title + "."; return true;
        }
    }
}
