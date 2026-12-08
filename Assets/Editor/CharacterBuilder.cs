using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Prepara a la Heroína (segundo personaje jugable): configura sus sprites (con el pivote ajustado para que pise el
/// suelo igual que el Cazador), crea sus animaciones y un AnimatorOverrideController que reemplaza los clips de
/// Player.controller. El juego lo carga desde Resources al elegir el personaje (ver PlayerRunStats).
/// </summary>
public static class CharacterBuilder
{
    private const string Dir = "Assets/Characters/Heroine";
    private const string BaseControllerPath = "Assets/Player.controller";
    private const string OverridePath = "Assets/Resources/HeroineAnimator.overrideController";

    // El pivote del Cazador queda 1.406 u sobre sus pies (los pies están en la fila inferior del cuadro).
    // La Heroína se dibuja a 14.5 px por unidad (≈10 % más grande) y su pivote debe quedar a la misma altura sobre los pies.
    private const float PixelsPerUnit = 14.5f;
    private const float PivotY = 1.406f * PixelsPerUnit / 64f;

    [MenuItem("Colossus/Construir Heroína")]
    public static void Build()
    {
        foreach (string folder in new[] { "Idle", "Run", "Jump", "Attack" }) ConfigureSprites(Dir + "/" + folder);

        if (!AssetDatabase.IsValidFolder(Dir + "/Animations")) AssetDatabase.CreateFolder(Dir, "Animations");
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");

        Sprite[] idle = Load("Idle"), run = Load("Run"), jump = Load("Jump"), attack = Load("Attack");

        AnimationClip idleClip = MakeClip("Heroine_Idle", idle, 0.16f, true);
        AnimationClip runClip = MakeClip("Heroine_Run", run, 0.08f, true);
        AnimationClip jumpClip = MakeClip("Heroine_Jump", jump, 0.1f, false);
        AnimationClip attackClip = MakeClip("Heroine_Attack", attack, 0.07f, false);
        // Sin dibujos de daño ni de muerte: se reutilizan cuadros del salto
        AnimationClip hurtClip = MakeClip("Heroine_Hurt", new[] { jump[0] }, 0.25f, false);
        AnimationClip deathClip = MakeClip("Heroine_Death", new[] { jump[jump.Length - 1] }, 1f, false);

        var baseController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseControllerPath);
        if (baseController == null) { Debug.LogError("[CharacterBuilder] Falta " + BaseControllerPath); return; }

        AssetDatabase.DeleteAsset(OverridePath);
        var over = new AnimatorOverrideController(baseController) { name = "HeroineAnimator" };
        var pairs = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();

        foreach (ChildAnimatorState child in baseController.layers[0].stateMachine.states)
        {
            var original = child.state.motion as AnimationClip;
            if (original == null) continue;

            AnimationClip replacement;
            string n = child.state.name;
            if (n.EndsWith("Idle")) replacement = idleClip;
            else if (n.EndsWith("Run")) replacement = runClip;
            else if (n.EndsWith("Jump")) replacement = jumpClip;
            else if (n.EndsWith("Attack")) replacement = attackClip;
            else if (n.EndsWith("Hurt")) replacement = hurtClip;
            else if (n.EndsWith("Death")) replacement = deathClip;
            else continue;
            pairs.Add(new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(original, replacement));
        }
        over.ApplyOverrides(pairs);
        AssetDatabase.CreateAsset(over, OverridePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"[CharacterBuilder] Heroína construida ({pairs.Count} animaciones).");
    }

    private static Sprite[] Load(string folder)
    {
        return AssetDatabase.FindAssets("t:Sprite", new[] { Dir + "/" + folder })
            .Select(AssetDatabase.GUIDToAssetPath).Distinct()
            .OrderBy(p => p, new NaturalComparer())
            .Select(AssetDatabase.LoadAssetAtPath<Sprite>).Where(s => s != null).ToArray();
    }

    private class NaturalComparer : System.Collections.Generic.IComparer<string>
    {
        public int Compare(string a, string b)
        {
            return string.Compare(Key(a), Key(b), System.StringComparison.Ordinal);
        }

        private static string Key(string path)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            string digits = new string(name.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray());
            string prefix = name.Substring(0, name.Length - digits.Length);
            return prefix + (digits.Length > 0 ? int.Parse(digits).ToString("D4") : "");
        }
    }

    private static void ConfigureSprites(string folder)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = PixelsPerUnit;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, PivotY);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            ti.SaveAndReimport();
        }
    }

    private static AnimationClip MakeClip(string name, Sprite[] frames, float frameTime, bool loop)
    {
        string path = $"{Dir}/Animations/{name}.anim";
        AssetDatabase.DeleteAsset(path);

        var clip = new AnimationClip { name = name, frameRate = 60f };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i * frameTime, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length * frameTime, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
}
