using System; using System.IO; using System.Linq; using System.Collections.Generic;
using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp;
// usage : syn <dossier des scripts> <fichier à regarder>... ; sans fichier : syntaxe seule de tout le dossier
string root = args[0];
var watch = new HashSet<string>(args.Skip(1).Select(Path.GetFullPath));
var opt = new CSharpParseOptions(LanguageVersion.CSharp9);
var trees = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories).Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), opt, Path.GetFullPath(f))).ToList();
int syn = 0;
foreach (var t in trees) foreach (var d in t.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error)) { syn++; Console.WriteLine(d); }
Console.WriteLine(trees.Count + " fichiers, " + syn + " erreurs de syntaxe");
if (watch.Count == 0) return;
string rt = Path.GetDirectoryName(typeof(object).Assembly.Location);
var refs = Directory.GetFiles(rt, "*.dll").Where(f => { try { System.Reflection.AssemblyName.GetAssemblyName(f); return true; } catch { return false; } }).Select(f => (MetadataReference)MetadataReference.CreateFromFile(f)).ToList();
var comp = CSharpCompilation.Create("x", trees, refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
// on ne garde que ce qui ne dépend pas des types d'Unity (absents ici)
var skip = new HashSet<string> { "CS0246", "CS0234", "CS0012", "CS0400", "CS0115", "CS0535", "CS0534" };
var unity = new HashSet<string> { "Mathf", "TextAlignmentOptions", "TextWrappingModes", "FontStyles", "Vector2", "Vector3", "Vector4", "Color", "Application", "Resources", "Debug", "Time", "Object", "Quaternion", "Screen", "Rect", "TextOverflowModes", "RenderTexture", "RenderTextureFormat", "TextureFormat", "Canvas", "Selectable", "EventTriggerType", "PointerEventData", "RenderMode", "Random", "GUIUtility", "Input", "KeyCode", "Graphics", "Shader", "Texture2D", "Sprite", "Mouse", "Keyboard", "InputSystem", "Key", "WaitForSecondsRealtime", "WaitForEndOfFrame", "FilterMode", "TextureWrapMode", "Camera", "AudioSettings", "HideFlags", "SystemInfo", "QualitySettings", "PlayerPrefs", "JsonUtility", "InputState", "Color32", "ScreenCapture", "GameObject", "RectTransformUtility", "LayoutRebuilder", "FontStyle", "TMP_Text", "VertexGradient", "Physics", "Cursor", "CursorLockMode" };
var keep = new HashSet<string> { "CS0128", "CS0136", "CS0165", "CS1061", "CS0117", "CS1501", "CS7036", "CS0103", "CS1503", "CS1739", "CS0841", "CS0111", "CS0102", "CS0101", "CS0229", "CS0121", "CS0120", "CS0122", "CS1620", "CS0177", "CS0161", "CS0200", "CS0191", "CS1612", "CS0428", "CS1955", "CS0149", "CS0305", "CS0308", "CS0411" };
var byId = new Dictionary<string, int>();
foreach (var d in comp.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error && !skip.Contains(d.Id)))
{
    string f = d.Location.SourceTree?.FilePath ?? "";
    if (!watch.Contains(f) || !keep.Contains(d.Id)) continue;
    if (d.Id == "CS0103" && unity.Any(u => d.GetMessage().Contains("'" + u + "'"))) continue;
    byId[d.Id] = byId.TryGetValue(d.Id, out int n) ? n + 1 : 1;
    var p = d.Location.GetLineSpan().StartLinePosition;
    Console.WriteLine(Path.GetFileName(f) + ":" + (p.Line + 1) + " " + d.Id + " " + d.GetMessage());
}
Console.WriteLine(string.Join(", ", byId.Select(kv => kv.Key + " x" + kv.Value)));
