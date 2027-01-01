using System.ComponentModel.DataAnnotations;
using PPlus;
using SoulsAssetPipeline.FLVERImporting;
using SoulsFormats;

namespace ERMaterialConvertTool.Modes;

public static partial class EditFlver
{
    private enum BulkMode
    {
        Single,
        Multiple
    }

    private static void ChangeMaterials(ref FLVER2 flver, ref string filePath)
    {
        bool materialLoop = true;
        MatNameDecision matNameDecisionKeep = 0;
        string? name = null;
        bool firstTime = true;

        var amountSelect = PromptPlus.Select<BulkMode>("How many materials to process?").Run();
        if (amountSelect.IsAborted) return;

        while (materialLoop)
        {
            if (!firstTime)
            {
                flver = Program.LoadFlver(ref filePath!)!;
            }

            var f = flver;
            firstTime = false;
            var materials = flver.Materials!;
            var mergedBank = MatInfoBank.GetMergedMatInfoBank();
            var erBank = MatInfoBank.GetERMatInfoBank();

            switch (amountSelect.Value)
            {
                case BulkMode.Single:
                {
                    var matSelect = PromptPlus
                        .Select<FLVER2.Material>("Select a material (press Esc to go back)")
                        .AddItems(materials)
                        .TextSelector(m => m.ToString(f, mergedBank).PromptPlusEscape())
                        .Run();
                    if (matSelect.IsAborted)
                    {
                        materialLoop = false;
                        break;
                    }

                    FLVER2.Material material = matSelect.Value;

                    var materialDecision =
                        PromptPlus.Select<GroupBy>("Choose action to perform (press Esc to go back)").Run();
                    if (materialDecision.IsAborted)
                    {
                        materialLoop = false;
                        break;
                    }

                    FLVER2MaterialInfoBank matInfoBank;
                    switch (materialDecision.Value)
                    {
                        case GroupBy.Single:
                            matInfoBank = MatInfoBank.GetERMatInfoBank();
                            if (ChangeMaterial(flver, filePath, material, mergedBank, matInfoBank, GroupBy.Single,
                                    false,
                                    ref matNameDecisionKeep, ref name))
                            {
                                PromptPlus.WriteLine("");
                                PromptPlus.WriteLine("Material conversion complete.");
                                PromptPlus.WriteLine("");
                            }

                            break;
                        case GroupBy.Shader:
                            matInfoBank = MatInfoBank.GetERMatInfoBank();
                            if (ChangeMaterial(flver, filePath, material, mergedBank, matInfoBank, GroupBy.Shader,
                                    false,
                                    ref matNameDecisionKeep, ref name))
                            {
                                PromptPlus.WriteLine("");
                                PromptPlus.WriteLine("Materials conversion complete.");
                                PromptPlus.WriteLine("");
                            }

                            break;
                        case GroupBy.MTD:
                            matInfoBank = MatInfoBank.GetERMatInfoBank();
                            if (ChangeMaterial(flver, filePath, material, mergedBank, matInfoBank, GroupBy.MTD, false,
                                    ref matNameDecisionKeep, ref name))
                            {
                                PromptPlus.WriteLine("");
                                PromptPlus.WriteLine("Materials conversion complete.");
                                PromptPlus.WriteLine("");
                            }

                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }
                    break;
                case BulkMode.Multiple:
                {
                    var matSelect = PromptPlus
                        .MultiSelect<FLVER2.Material>("Select materials (press Esc to go back)")
                        .AddItems(materials)
                        .TextSelector(m => m.ToString(f, mergedBank).PromptPlusEscape())
                        .Run();
                    if (matSelect.IsAborted)
                    {
                        materialLoop = false;
                        break;
                    }

                    var chosenMaterials = matSelect.Value.ToList();

                    var select = PromptPlus
                        .Select<FLVER2MaterialInfoBank.MaterialDef>(
                            $"Select replacement material")
                        .TextSelector(a => $"{a.MTD} | {a.Shader}".PromptPlusEscape())
                        .AddItems(erBank.MaterialDefs.Values)
                        .Run();
                    if (select.IsAborted)
                    {
                        materialLoop = false;
                        break;
                    }
                    var tarMatDef = select.Value;

                    var mtdDecisionPrompt = PromptPlus
                        .Select<MatNameDecision>("Which MATBIN file to point the material at?")
                        .Run();
                    if (mtdDecisionPrompt.IsAborted)
                    {
                        materialLoop = false;
                        break;
                    }
                    MatNameDecision nameDecision = mtdDecisionPrompt.Value;

                    string? refName = null;
                    foreach (FLVER2.Material material in chosenMaterials)
                    {
                        ChangeMaterial(flver, filePath, material, mergedBank, erBank, GroupBy.Single, true, ref nameDecision, ref refName, tarMatDef: tarMatDef);
                    }
                    Program.SaveFlver(ref flver, ref filePath, true);

                    return;
                }
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}