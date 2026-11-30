using System;
using System.Collections.Generic;
using System.Text;
using CommandSystem;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.API.Features.Items;
using Exiled.API.Features.Items.Keycards;
using UnityEngine;

namespace NDocuments
{
    public sealed partial class NDocumentsPlugin
    {
        private static readonly Dictionary<string, DocumentRecord> ScpFiles = BuildScpFiles();
        internal readonly Dictionary<string, DocumentRecord> CustomScpFiles = new Dictionary<string, DocumentRecord>(StringComparer.OrdinalIgnoreCase);

        internal bool TryGetScpFile(string selector, out DocumentRecord record)
        {
            string id = NormalizeScpSelector(selector);
            if (CustomScpFiles.TryGetValue(id, out record))
                return true;
            return ScpFiles.TryGetValue(id, out record);
        }

        internal string GetScpFileList()
        {
            StringBuilder text = new StringBuilder();
            text.Append("PLAYABLE: 049, 049-2, 079, 096, 106, 173, 939\n").Append(
                "ITEMS: Anti-Cola, 018, 127, 207, 244, 268, 500, 1344, 1509, 1576, 1853, 2176\n" +
                "ENVIRONMENT: 330, 914\n" +
                "EVENT / ADMIN: 021-J, 559, 956, 1507, 2536, 3114");
            if (CustomScpFiles.Count > 0)
            {
                text.Append("\nCUSTOM: ");
                bool first = true;
                foreach (string id in CustomScpFiles.Keys)
                {
                    if (!first) text.Append(", ");
                    text.Append(id);
                    first = false;
                }
            }
            text.Append("\nUse .scpfile <number>, for example .scpfile 173");
            return text.ToString();
        }

        internal void ReloadCustomScpFiles()
        {
            CustomScpFiles.Clear();
            if (Config == null || Config.CustomScpDocuments == null)
                return;

            for (int i = 0; i < Config.CustomScpDocuments.Count; i++)
            {
                CustomScpDocumentConfig entry = Config.CustomScpDocuments[i];
                if (entry == null || !entry.IsEnabled)
                    continue;
                string id = NormalizeScpSelector(entry.Id);
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(entry.Title) ||
                    string.IsNullOrWhiteSpace(entry.Body))
                {
                    Log.Warn("Skipped custom SCP document " + (i + 1) + ": id, title, and body are required.");
                    continue;
                }
                CustomScpFiles[id] = new DocumentRecord
                {
                    RecordId = id,
                    OwnerId = string.Empty,
                    Title = entry.Title.Trim(),
                    DocumentType = string.IsNullOrWhiteSpace(entry.Category) ? "SCP ARCHIVE" : entry.Category.Trim(),
                    IssuedBy = string.IsNullOrWhiteSpace(entry.IssuedBy) ? "SITE-02 RESEARCH DIVISION" : entry.IssuedBy.Trim(),
                    Body = entry.Body.Trim(),
                    Notes = entry.Notes == null ? string.Empty : entry.Notes.Trim(),
                    UpdatedUtc = DateTime.UtcNow,
                };
            }
            if (CustomScpFiles.Count > 0)
                Log.Info("Loaded " + CustomScpFiles.Count + " custom SCP archive document(s) from config.");
        }

        private static Dictionary<string, DocumentRecord> BuildScpFiles()
        {
            Dictionary<string, DocumentRecord> files = new Dictionary<string, DocumentRecord>(StringComparer.OrdinalIgnoreCase);

            AddScp(files, "049", "SCP-049", "PLAYABLE ENTITY",
                "A humanoid resembling a plague doctor. Direct contact can rapidly incapacitate a person, and suitable corpses may be reanimated as SCP-049-2.",
                "Keep distance. Do not permit access to casualties.");
            AddScp(files, "049-2", "SCP-049-2", "REANIMATED ENTITY",
                "A corpse altered and revived by SCP-049. Instances show limited reasoning, remain loyal to SCP-049, and attack with close-range force.",
                "Avoid close contact and isolate bodies from SCP-049.");
            AddScp(files, "079", "SCP-079", "ARTIFICIAL INTELLIGENCE",
                "An adaptive computer intelligence connected to Site-02 systems. It observes through cameras and can control doors, lighting, lockdowns, and Tesla gates.",
                "Activate all emergency generators, then initiate chamber overcharge.");
            AddScp(files, "096", "SCP-096", "HOSTILE HUMANOID",
                "A pale humanoid that becomes violently enraged when its face is observed. During a rage it pursues marked observers with extreme speed and strength.",
                "Do not view the face. Break visual contact and clear its route.");
            AddScp(files, "106", "SCP-106", "HOSTILE HUMANOID",
                "A corrosive humanoid capable of stalking through the facility and sending victims into a hostile pocket dimension.",
                "Maintain range. Expect sudden repositioning and avoid corrosion trails.");
            AddScp(files, "173", "SCP-173", "ANIMATE SCULPTURE",
                "A concrete sculpture that moves at lethal speed while unobserved. Nearby targets may be killed instantly when line of sight is lost.",
                "Maintain continuous observation and coordinate blinking with a team.");
            AddScp(files, "939", "SCP-939", "PREDATORY ENTITY",
                "A blind predator that tracks sound and nearby movement. It can imitate human speech and use an amnestic cloud to confuse prey.",
                "Move quietly, distrust unsupported voices, and leave affected areas.");

            AddScp(files, "anti-cola", "Anti-Cola", "ANOMALOUS CONSUMABLE",
                "A rare SCP-914 product that slows the user while restoring health. Its effect can prevent one otherwise fatal injury before being consumed.",
                "Do not combine casually with other anomalous stimulants.");
            files["anti207"] = files["anti-cola"];
            files["o207"] = files["anti-cola"];
            AddScp(files, "018", "SCP-018", "ANOMALOUS PROJECTILE",
                "A small ball with extreme energy retention. Each impact increases its speed, turning repeated ricochets into a severe impact hazard.",
                "Deploy only in cleared spaces and seek cover immediately.");
            AddScp(files, "127", "SCP-127", "LIVING FIREARM",
                "A biological firearm that regenerates ammunition and grants its holder a temporary protective shield. Continued use improves its combat performance.",
                "Store in its secured Heavy Containment locker when not under test.");
            AddScp(files, "207", "SCP-207", "ANOMALOUS CONSUMABLE",
                "A cola bottle that greatly improves mobility while continuously damaging the consumer, especially during movement. Multiple doses increase both effects.",
                "Monitor health and remove the effect before prolonged exertion.");
            AddScp(files, "244", "SCP-244", "ANOMALOUS VASE",
                "A freezing vase that releases dense cold fog when placed. Exposure reduces visibility and can rapidly harm living subjects.",
                "Do not remain inside the fog; relocate or remove the vase.");
            AddScp(files, "268", "SCP-268", "CONCEALMENT DEVICE",
                "A worn cap that temporarily prevents most observers from noticing the user. Direct interaction or hostile action ends the concealment.",
                "Track the last known position and watch doors for movement.");
            AddScp(files, "500", "SCP-500", "MEDICAL ANOMALY",
                "A red tablet capable of restoring health and removing most harmful conditions shortly after consumption.",
                "Reserve for severe injury or anomalous contamination.");
            AddScp(files, "1344", "SCP-1344", "ANOMALOUS EYEWEAR",
                "Modified goggles that reveal nearby living signatures through walls at the cost of impaired vision. Removing them after activation causes catastrophic eye trauma.",
                "Once worn, do not remove. SCP-500 cannot reverse full removal damage.");
            AddScp(files, "1509", "SCP-1509", "ANOMALOUS BLADE",
                "A bladed weapon that produces a protective effect for its holder. Killing a human with it can return a fallen allied entity to the fight.",
                "Treat as a lethal weapon and prevent hostile recovery.");
            AddScp(files, "1576", "SCP-1576", "COMMUNICATION DEVICE",
                "An Edison phonograph that temporarily allows its operator to communicate with the dead. The effect ends after a short period and requires time to recover.",
                "Information received from deceased personnel remains unverified.");
            AddScp(files, "1853", "SCP-1853", "PERFORMANCE ENHANCER",
                "An injectable compound that improves weapon handling, item use, and physical coordination when danger is nearby.",
                "The effect does not stack. Avoid unsafe cross-testing with SCP-207.");
            AddScp(files, "2176", "SCP-2176", "ELECTRICAL DISRUPTOR",
                "A fragile Ghostlight bulb. When shattered it alters room lighting and doors, disrupts SCP-079, and can trigger then disable Tesla gates.",
                "Throw with care; the room state determines the exact result.");

            AddScp(files, "330", "SCP-330", "ANOMALOUS CANDY BOWL",
                "A bowl offering candies with varied anomalous effects. Taking more than two pieces triggers immediate and severe punishment.",
                "Take no more than two. Count all pieces removed by the same person.");
            AddScp(files, "914", "SCP-914", "CLOCKWORK MACHINE",
                "A large mechanism that processes items or people according to Rough, Coarse, 1:1, Fine, and Very Fine settings. Results vary by input and setting.",
                "Human testing is hazardous. Secure both intake and output booths.");

            AddScp(files, "021-j", "SCP-021-J", "EVENT ANOMALY",
                "An anomalous water bottle documented as exceptionally evil. Consumption causes the subject to become similarly evil.",
                "Event-only object. Handle with the seriousness its spelling permits.");
            AddScp(files, "559", "SCP-559", "EVENT ANOMALY",
                "A birthday cake whose candles temporarily turn a subject into a child, improving movement while reducing weapon handling. Affected subjects attract SCP-956.",
                "Seasonal object. Keep affected personnel away from SCP-956.");
            AddScp(files, "956", "SCP-956", "EVENT ANOMALY",
                "A hostile piñata that targets children created by SCP-559 and may also react to carried candy. Prolonged proximity can immobilize victims.",
                "Leave its danger radius immediately when the warning tone begins.");
            AddScp(files, "1507", "SCP-1507", "EVENT ENTITY",
                "Hostile plastic flamingos that attack as a flock. Individual instances are fragile, but nearby flock members recover and move faster together.",
                "Separate the flock and prevent vocalization near fallen instances.");
            AddScp(files, "2536", "SCP-2536", "EVENT ANOMALY",
                "A teleporting Christmas tree that appears near personnel and provides context-sensitive gifts. Contents may be helpful, dangerous, or actively hostile.",
                "Seasonal object. Inspect gifts before opening and clear live hazards.");
            AddScp(files, "3114", "SCP-3114", "ADMIN-SPAWN ENTITY",
                "An animate skeleton able to steal a corpse's appearance and imitate the victim among humans. Its disguise conceals its identity but prevents normal attacks.",
                "Verify identities carefully. Available through Remote Admin outside events.");

            return files;
        }

        private static void AddScp(Dictionary<string, DocumentRecord> files, string id, string title,
            string type, string body, string notes)
        {
            files[id] = new DocumentRecord
            {
                RecordId = id,
                OwnerId = string.Empty,
                Title = title,
                DocumentType = type,
                IssuedBy = "SITE-02 RESEARCH DIVISION",
                Body = body,
                Notes = notes,
                UpdatedUtc = DateTime.UtcNow,
            };
        }

        private static string NormalizeScpSelector(string selector)
        {
            string value = (selector ?? string.Empty).Trim().ToLowerInvariant()
                .Replace("_", "-").Replace(" ", string.Empty);
            if (value.StartsWith("scp-")) value = value.Substring(4);
            else if (value.StartsWith("scp")) value = value.Substring(3).TrimStart('-');
            if (value == "anticola" || value == "anti-cola") return "anti-cola";
            return value;
        }
    }

    internal static class ScpArchiveTools
    {
        internal static Item GiveScpFile(NDocumentsPlugin plugin, Player player, DocumentRecord record)
        {
            Item item = player.AddItem(ItemType.KeycardCustomSite02);
            Site02Keycard card = item as Site02Keycard;
            if (card != null)
            {
                card.ItemName = record.Title + " File";
                card.Permissions = KeycardPermissions.None;
                card.PermissionsColor = Color.clear;
                card.Color = new Color32(225, 229, 224, 255);
                card.NameTag = record.Title;
                card.Label = "SCP ARCHIVE";
                card.LabelColor = new Color32(120, 24, 31, 255);
                card.Wear = 0;
            }
            if (item != null)
            {
                plugin.Dossiers[item.Serial] = new DossierReference
                {
                    Kind = "scp", OwnerId = string.Empty, RecordId = record.RecordId,
                };
                player.CurrentItem = item;
            }
            return item;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class ScpListCommand : ICommand
    {
        public string Command { get { return "scplist"; } }
        public string[] Aliases { get { return new[] { "scparchive" }; } }
        public string Description { get { return "Lists the built-in SCP archive files."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (NDocumentsPlugin.Instance == null || Player.Get(sender) == null)
            {
                response = "Players only.";
                return false;
            }
            response = NDocumentsPlugin.Instance.GetScpFileList();
            return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class ScpFileCommand : ICommand
    {
        public string Command { get { return "scpfile"; } }
        public string[] Aliases { get { return new[] { "getscpfile", "scpdoc" }; } }
        public string Description { get { return "Spawns a short physical SCP archive document."; } }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            NDocumentsPlugin plugin = NDocumentsPlugin.Instance;
            Player player = Player.Get(sender);
            if (plugin == null || player == null)
            {
                response = "Players only.";
                return false;
            }

            string selector = DocumentCommandTools.Join(arguments);
            if (string.IsNullOrWhiteSpace(selector))
            {
                response = "Usage: .scpfile <number> | Use .scplist to see available files.";
                return false;
            }

            DocumentRecord record;
            if (!plugin.TryGetScpFile(selector, out record))
            {
                response = "SCP file not found. Use .scplist to see available files.";
                return false;
            }
            if (ScpArchiveTools.GiveScpFile(plugin, player, record) == null)
            {
                response = "Your inventory could not accept the archive file.";
                return false;
            }

            response = record.Title + " archive file issued. Hold it to read or hand it to another player.";
            return true;
        }
    }
}
