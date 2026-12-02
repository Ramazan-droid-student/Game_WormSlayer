using UnityEngine;


public class FpsCounter : MonoBehaviour
{
    private float accum; private int frames; private float fps;
    private float timer;
    private GUIStyle style;

    private void Update()
    {
        accum += Time.unscaledDeltaTime; frames++; timer += Time.unscaledDeltaTime;
        if (timer >= 0.5f) { fps = frames / accum; accum = 0; frames = 0; timer = 0; }
    }

    private void OnGUI()
    {
        if (style == null)
            style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.04f), fontStyle = FontStyle.Bold };
        style.normal.textColor = fps >= 30f ? Color.green : Color.red;
        GUI.Label(new Rect(Screen.width * 0.02f, Screen.height * 0.02f, 400, 80), $"FPS: {fps:0}", style);
    }
}