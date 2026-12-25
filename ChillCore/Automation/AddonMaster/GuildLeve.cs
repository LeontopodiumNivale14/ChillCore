using ChillCore.GameHelpers;
using ChillCore.Logging;
using ChillCore.Services;
using ChillCore.Throttlers;
using Dalamud.Memory;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using System.Collections.Generic;
using ValueType = FFXIVClientStructs.FFXIV.Component.GUI.AtkValueType;

namespace ChillCore.Automation;

// Moved over from ChilledLeves. Originally from Lim's Battlevest:
// https://github.com/NightmareXIV/Battlevest/blob/main/Battlevest/GuildLeve.cs

public partial class AddonMaster
{
    public unsafe class GuildLeve : AddonMasterBase<AddonGuildLeve>
    {
        public GuildLeve(nint addon) : base(addon) { }
        public GuildLeve(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Levequest board";

        public uint NumEntries => Addon->AtkValues[25].UInt;
        public string SelectedLeve => MemoryHelper.ReadSeStringNullTerminated((nint)Addon->AtkValues[1233].String.Value).TextValue;
        public uint SelectedLeveId => Addon->AtkValues[1489].UInt;
        public uint JobAmount => Addon->AtkValues[6].UInt;

        public AtkComponentRadioButton* Carpenter_MinerButton => Radio(15);
        public AtkComponentRadioButton* Blacksmith_BotanistButton => Radio(16);
        public AtkComponentRadioButton* Armourer_FisherButton => Radio(17);
        public AtkComponentRadioButton* GoldsmithButton => Radio(18);
        public AtkComponentRadioButton* LeatherworkerButton => Radio(19);
        public AtkComponentRadioButton* WeaverButton => Radio(20);
        public AtkComponentRadioButton* AlchemistButton => Radio(21);
        public AtkComponentRadioButton* CulinarianButton => Radio(22);

        // Stb+ buttons. They stopped making battle leves here
        public AtkComponentRadioButton* FieldCraftButton => Radio(12);
        public AtkComponentRadioButton* TradeCraftButton => Radio(13);

        // ARR -> HW boards. These 3 only exist IF battlecraft is an option, otherwise it's using the 2 above
        public AtkComponentRadioButton* TradeCraft_Button => Radio(11);
        public AtkComponentRadioButton* FieldCraft_Button => Radio(10);
        public AtkComponentRadioButton* Battlecraft_Button => Radio(9);

        private AtkComponentRadioButton* Radio(uint nodeId) => Addon->GetComponentNodeById(nodeId)->GetAsAtkComponentRadioButton();

        /// <summary>
        /// Clicks on the category tab, then on the job tab for <paramref name="job"/> <br></br>
        /// Need to keep calling this (so like in a task), it returns true once both of them are selected
        /// </summary>
        public bool SelectJob(Job job, uint level)
        {
            const string tag = "GuildLeve Addon: Correct Tab";

            if ((uint)job >= 19)
            {
                if (IceThrottler.Throttle("GuildLeve Error"))
                    IceLogging.Error("Somehow we're outside the range of the job we're expecting??? Gonna exit here", tag);
                return false;
            }

            var isGatherer = job is Job.FSH or Job.BTN or Job.MIN;
            AtkComponentRadioButton* category = level < 60
                ? (isGatherer ? FieldCraft_Button : TradeCraft_Button)
                : (isGatherer ? FieldCraftButton : TradeCraftButton);

            IceLogging.Verbose($"Report: Job: {job} | Level: {level} | Gatherer: {isGatherer}", tag);

            if (!SelectRadio(category, "Selecting Fieldcraft"))
                return false;

            var radioId = isGatherer ? (uint)job - 1 : (uint)job + 7;
            if (!SelectRadio(Radio(radioId), "Selecting job button"))
            {
                IceLogging.Verbose($"Selecting the proper job button... hopefully. Job: {job}", tag);
                return false;
            }

            IceLogging.Verbose("Job button is selected, continuing", tag);
            return true;
        }

        /// <summary>True if it's already selected. Otherwise it clicks it (throttled) and returns false</summary>
        private bool SelectRadio(AtkComponentRadioButton* button, string throttleName)
        {
            if (button->IsSelected)
                return true;
            if (IceThrottler.Throttle(throttleName))
            {
                ClickButtonIfEnabled(button);
                button->IsSelected = true;
                button->SetActive();
            }
            return false;
        }

        public Levequest[] Levequests
        {
            get
            {
                var ret = new List<Levequest>();
                for (var i = 0; i < NumEntries; i++)
                {
                    var leveName = Addon->AtkValues[626 + i * 2];
                    var leveLevel = Addon->AtkValues[627 + i * 2];
                    if (!leveName.Type.EqualsAny(ValueType.String, ValueType.ManagedString, ValueType.ConstString))
                        break;

                    var leve = new Levequest(this, i)
                    {
                        Name = MemoryHelper.ReadSeStringNullTerminated((nint)leveName.String.Value).TextValue,
                    };
                    if (leveLevel.Type.EqualsAny(ValueType.String, ValueType.ManagedString, ValueType.ConstString))
                        leve.Level = MemoryHelper.ReadSeStringNullTerminated((nint)leveLevel.String.Value).TextValue;
                    ret.Add(leve);
                }
                return [.. ret];
            }
        }

        public class Levequest(GuildLeve master, int index)
        {
            public string Name = "";
            public string? Level;

            public void Select()
            {
                foreach (var row in Svc.Data.GetExcelSheet<Leve>())
                {
                    if (row.Name.ToString() == Name)
                    {
                        Callback.Fire(master.Base, true, 13, index, (int)row.RowId);
                        return;
                    }
                }
                IceLog.Error($"Failed to select levequest, requested name not found: {Name}");
            }
        }

        public void Close() => Callback.Fire(Base, true, -1);
        public void SelectProperLeve(uint leveId) => Callback.Fire(Base, true, 13, 0, leveId);
    }

    public unsafe class GuildLeveDifficulty : AddonMasterBase<AddonGuildLeveDifficulty>
    {
        public GuildLeveDifficulty(nint addon) : base(addon) { }
        public GuildLeveDifficulty(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Levequest difficulty select";

        public AtkComponentButton* Cancel => Addon->GetComponentButtonById(8);
        public AtkComponentButton* Confirm => Addon->GetComponentButtonById(7);

        public void SliderLevel(int level) => Callback.Fire(Base, true, 3, level);

        public void Yes() => ClickButtonIfEnabled(Confirm);
        public void No() => ClickButtonIfEnabled(Cancel);
    }
}
