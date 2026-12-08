using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pantalla donde se elige 1 reliquia entre 3 al azar (el juego queda en pausa mientras está abierta).</summary>
public static class RelicPanel
{
    public static IEnumerator Show()
    {
        var offers = RelicCatalog.All.Where(r => !RunState.HasRelic(r)).OrderBy(_ => Random.value).Take(3).ToList();
        if (offers.Count == 0) yield break;

        RunPanels.SetPaused(true);
        Canvas canvas = UiKit.CreateCanvas("ReliquiasCanvas", 300);
        Transform root = canvas.transform;
        Color gold = new Color(1f, 0.78f, 0.25f);

        UiKit.MakeImage("Fondo", root, new Color(0f, 0f, 0f, 0.72f), UiKit.Center, Vector2.zero, new Vector2(4000f, 3000f));
        UiKit.MakeImage("Borde", root, gold, UiKit.Center, Vector2.zero, new Vector2(1796f, 756f));
        UiKit.MakeImage("Panel", root, new Color(0.07f, 0.03f, 0.12f, 0.98f), UiKit.Center, Vector2.zero, new Vector2(1780f, 740f));
        UiKit.MakeText(root, "Titulo", "ELIGE UNA RELIQUIA", 64, gold, UiKit.Center, new Vector2(0f, 300f), new Vector2(1400f, 90f),
                       TextAnchor.MiddleCenter, FontStyle.Bold);
        UiKit.MakeText(root, "Sub", "Cambia tu estilo de juego: solo puedes quedarte con una", 32, new Color(0.78f, 0.76f, 0.86f),
                       UiKit.Center, new Vector2(0f, 225f), new Vector2(1400f, 50f));

        bool done = false;
        Button first = null;
        for (int i = 0; i < offers.Count; i++)
        {
            RelicType relic = offers[i];
            float x = (i - (offers.Count - 1) * 0.5f) * 560f;

            UiKit.MakeImage("Carta" + i, root, new Color(0.16f, 0.08f, 0.24f, 1f), UiKit.Center, new Vector2(x, -10f), new Vector2(520f, 330f));
            UiKit.MakeText(root, "Nombre" + i, RelicCatalog.Name(relic), 42, gold, UiKit.Center, new Vector2(x, 90f), new Vector2(500f, 70f),
                           TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.MakeText(root, "Desc" + i, RelicCatalog.Description(relic), 32, Color.white, UiKit.Center, new Vector2(x, -10f),
                           new Vector2(470f, 140f), TextAnchor.UpperCenter, FontStyle.Normal, true);
            Button b = UiKit.MakeButton(root, "Elegir" + i, "ELEGIR", 38, UiKit.Center, new Vector2(x, -110f), new Vector2(300f, 70f),
                                        new Color(0.36f, 0.16f, 0.5f, 1f), () => { RunState.AddRelic(relic); done = true; });
            if (first == null) first = b;
        }
        UiKit.SelectDefault(first);

        yield return new WaitUntil(() => done);

        Object.Destroy(canvas.gameObject);
        RunPanels.SetPaused(false);
    }
}
