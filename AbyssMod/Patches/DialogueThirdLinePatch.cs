using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using Project.Novel;

namespace AbyssMod.Patches;

/// <summary>
/// Adds support for three or more lines in the main dialogue box.
///
/// NovelText.Show only knows two vertical positions: LineYPos[0] for the first line and
/// LineYPos[1] for everything after a line break, so a third line is drawn on top of the second.
/// Letters are revealed by index and the message log renders its own text, so moving the letters
/// vertically is enough and affects neither the typing animation nor the log.
/// </summary>
[HarmonyPatch]
public static class DialogueThirdLinePatch
{
    private const int NativeLineCount = 2;

    // Row distance of the normal window. The R18 window natively uses 64, which would push the
    // third line off the bottom of the screen.
    private const float LineSpacing = 50f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NovelText), nameof(NovelText.Show))]
    public static void AfterShow(List<Letter> letters)
    {
        if (letters == null)
            return;

        if (CountVisibleLines(letters) <= NativeLineCount)
            return;

        if (!TryGetFirstLineY(letters, out float firstY))
            return;

        int line = 0;
        for (int i = 0; i < letters.Count; i++)
        {
            var letter = letters[i];
            if (letter.isNewLineCode)
            {
                line++;
                continue;
            }

            var position = letter.obj.transform.localPosition;
            position.y = firstY - line * LineSpacing;
            letter.obj.transform.localPosition = position;
        }
    }

    /// <summary>
    /// Index of the last line containing something visible, plus one. Finished messages end with a
    /// "&lt;br&gt; " sentinel, which must not count as a line.
    /// </summary>
    private static int CountVisibleLines(List<Letter> letters)
    {
        int line = 0;
        int visible = 0;
        for (int i = 0; i < letters.Count; i++)
        {
            var letter = letters[i];
            if (letter.isNewLineCode)
                line++;
            else if (!string.IsNullOrWhiteSpace(letter.rawText))
                visible = line + 1;
        }
        return visible;
    }

    private static bool TryGetFirstLineY(List<Letter> letters, out float firstY)
    {
        firstY = 0f;
        if (letters[0].isNewLineCode)
            return false;

        firstY = letters[0].obj.transform.localPosition.y;
        return true;
    }
}
