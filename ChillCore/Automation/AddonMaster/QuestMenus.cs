using ChillCore.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using System.Text.RegularExpressions;

namespace ChillCore.Automation;

// Ported from ECommons (MIT, NightmareXIV): JournalDetail, JournalResult, Request, Gathering

public partial class AddonMaster
{
    public unsafe class JournalDetail : AddonMasterBase<AddonJournalDetail>
    {
        public JournalDetail(nint addon) : base(addon) { }
        public JournalDetail(void* addon) : base(addon) { }

        public bool CanInitiate => Addon->InitiateButton->AtkResNode->IsVisible() && Addon->InitiateButton->IsEnabled;

        /// <summary>Row id of the leve that's currently showing in the journal, or 0 if there isn't one</summary>
        public uint SelectedLeveId => TryGetSelectedLeveId(out var id) ? id : 0;

        /// <summary>Grabs the leve that's being shown from AgentLeveQuest</summary>
        public bool TryGetSelectedLeveId(out uint leveId)
        {
            leveId = 0;
            var agent = AgentLeveQuest.Instance();
            if (agent == null || agent->LeveRowId == 0) return false;
            leveId = agent->LeveRowId;
            return true;
        }

        public override string AddonDescription { get; } = "Quest detail window";

        public void AcceptMap() => ClickButtonIfEnabled(Addon->AcceptMapButton);
        public void Initiate() => ClickButtonIfEnabled(Addon->InitiateButton);
        public void AbandonDecline() => ClickButtonIfEnabled(Addon->AbandonDeclineButton);
    }

    public unsafe class JournalResult : AddonMasterBase<AddonJournalResult>
    {
        public JournalResult(nint addon) : base(addon) { }
        public JournalResult(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Quest completion window";

        public void Complete() => ClickButtonIfEnabled(Addon->CompleteButton);
        public void Decline() => ClickButtonIfEnabled(Addon->DeclineButton);
    }

    public unsafe class Request : AddonMasterBase<AddonRequest>
    {
        public Request(nint addon) : base(addon) { }
        public Request(void* addon) : base(addon) { }

        public AtkComponentButton* HandOverButton => Base->GetComponentButtonById(14);
        public AtkComponentButton* CancelButton => Base->GetComponentButtonById(15);

        public void HandOver() => ClickButtonIfEnabled(HandOverButton);
        public void Cancel() => ClickButtonIfEnabled(CancelButton);

        public bool IsHandOverEnabled => HandOverButton->IsEnabled;

        // NOTE: The loop in ECommons was `for (i = 3; i >= 7; i++)`, which... never actually runs. So it always returned true
        // Keeping it that way (always true) until I can check it in game, so don't rely on this one
        public bool IsFilled => true;

        public override string AddonDescription { get; } = "Item request window";
    }

    public unsafe partial class Gathering : AddonMasterBase<AddonGathering>
    {
        public Gathering(nint addon) : base(addon) { }
        public Gathering(void* addon) : base(addon) { }

        public int CurrentIntegrity => ParseNumber(Addon->GetTextNodeById(9)->NodeText.ToString());
        public int TotalIntegrity => ParseNumber(Addon->GetTextNodeById(12)->NodeText.ToString());

        public GatheredItem[] GatheredItems
        {
            get
            {
                var gatheredItems = new GatheredItem[8];
                for (var i = 0; i < gatheredItems.Length; i++)
                    gatheredItems[i] = new GatheredItem(this, Addon, Addon->GatheredItemComponentCheckbox[i], i);
                return gatheredItems;
            }
        }

        public override string AddonDescription { get; } = "Gathering window";

        public class GatheredItem(Gathering addonMaster, AddonGathering* addon, AtkComponentCheckBox* checkbox, int index)
        {
            public AtkComponentCheckBox* CheckBox => checkbox;
            public bool IsEnabled => CheckBox->IsEnabled;
            public string ItemName => CheckBox->GetTextNodeById(23)->GetAsAtkTextNode()->NodeText.ToString();
            public uint ItemID => addon->ItemIds[index];
            public bool IsCollectable => Svc.Data.GetExcelSheet<Item>().GetRowOrDefault(ItemID)?.IsCollectable ?? false;
            public int ItemLevel => ParseNumber(CheckBox->GetTextNodeById(21)->GetAsAtkTextNode()->NodeText.ToString());
            public int GatherChance => ParseNumber(CheckBox->GetTextNodeById(10)->GetAsAtkTextNode()->NodeText.ToString());
            public int BoonChance => ParseNumber(CheckBox->GetTextNodeById(16)->GetAsAtkTextNode()->NodeText.ToString());

            public void Gather() => addonMaster.ClickCheckboxIfEnabled(CheckBox);
        }

        private static int ParseNumber(string s)
        {
            var match = ExtractNumber().Match(s);
            return match.Success ? int.Parse(match.Value) : 0;
        }

        [GeneratedRegex(@"\d+")]
        private static partial Regex ExtractNumber();
    }
}
