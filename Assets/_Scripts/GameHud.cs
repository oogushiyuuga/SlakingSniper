using UnityEngine;

public static class GameHud
{
    static GUIStyle boxStyle;

    public static void Box(
        Rect rect,
        string text,
        int fontSize = 22)
    {
        if (boxStyle == null)
        {
            boxStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                fontStyle = FontStyle.Bold
            };

            boxStyle.normal.textColor = Color.white;
        }

        boxStyle.fontSize = fontSize;
        GUI.Box(rect, text, boxStyle);
    }

    public static void CenteredBox(
        float y,
        float width,
        float height,
        string text,
        int fontSize = 22)
    {
        width = Mathf.Min(width, Screen.width - 32f);

        float x = (Screen.width - width) * 0.5f;

        Box(
            new Rect(x, y, width, height),
            text,
            fontSize);
    }
}