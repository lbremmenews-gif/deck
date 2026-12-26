// Faux types pour la vérification sans Unity (voir verif.sh) : des signatures seulement, rien ne tourne. À compléter quand il en manque une.
using UnityEngine; using UnityEngine.UI; using System;
namespace TMPro {
 public enum TextAlignmentOptions { Center, Top, TopLeft, TopRight, Midline, MidlineLeft, MidlineRight, Left, Right, Bottom, BottomLeft, BottomRight, Baseline, BaselineLeft, BaselineRight, Capline, TopJustified, Justified, CenterGeoAligned }
 public enum TextWrappingModes { NoWrap, Normal, PreserveWhitespace, PreserveWhitespaceNoWrap }
 public enum TextOverflowModes { Overflow, Ellipsis, Masking, Truncate, ScrollRect, Page, Linked }
 public enum VertexSortingOrder { Normal, Reverse }
 [Flags] public enum FontStyles { Normal=0, Bold=1, Italic=2, Underline=4, LowerCase=8, UpperCase=16, SmallCaps=32, Strikethrough=64 }
 public enum FontWeight { Regular=400, Bold=700 }
 public class TMP_Asset : ScriptableObject { public Material material; }
 public enum AtlasPopulationMode { Static, Dynamic, DynamicOS }
 public static class TMP_Settings { public static System.Collections.Generic.List<TMP_FontAsset> fallbackFontAssets { get; set; } }
 public class TMP_FontAsset : TMP_Asset { public static TMP_FontAsset CreateFontAsset(Font font, int samplingPointSize, int atlasPadding, UnityEngine.TextCore.LowLevel.GlyphRenderMode renderMode, int atlasWidth, int atlasHeight, AtlasPopulationMode atlasPopulationMode = AtlasPopulationMode.Dynamic, bool enableMultiAtlasSupport = true)=>null; public System.Collections.Generic.List<TMP_FontAsset> fallbackFontAssetTable; public bool HasCharacter(char c, bool a=false, bool b=false)=>false; }
 public class TMP_Text : MaskableGraphic { public virtual string text { get; set; } public float fontSize, fontSizeMin, fontSizeMax, characterSpacing, lineSpacing, paragraphSpacing, wordSpacing, outlineWidth, preferredWidth, preferredHeight, alpha; public bool enableAutoSizing, richText, overrideColorTags, isTextOverflowing, enableVertexGradient; public int maxVisibleCharacters, maxVisibleLines, maxVisibleWords; public Color32 outlineColor; public FontStyles fontStyle; public FontWeight fontWeight; public TMP_FontAsset font; public Material fontSharedMaterial, fontMaterial; public TextWrappingModes textWrappingMode; public TextOverflowModes overflowMode; public TextAlignmentOptions alignment; public Vector4 margin; public Bounds bounds, textBounds; public TMP_TextInfo textInfo; 
  public Vector2 GetPreferredValues(string t, float w, float h)=>default; public Vector2 GetPreferredValues(string t)=>default; public Vector2 GetPreferredValues()=>default; public Vector2 GetPreferredValues(float w,float h)=>default; public void ForceMeshUpdate(bool a=false,bool b=false){} public Vector2 GetRenderedValues(bool b)=>default; }
 public struct TMP_CharacterInfo { public Vector3 bottomLeft, topLeft, topRight, bottomRight; public bool isVisible; public int lineNumber, index; public char character; public float baseLine, ascender, descender, origin, xAdvance; }
 public struct TMP_LineInfo { public int firstCharacterIndex, lastCharacterIndex, firstVisibleCharacterIndex, lastVisibleCharacterIndex, characterCount; public float width, length, baseline, ascender, descender; }
 public class TMP_TextInfo { public TMP_CharacterInfo[] characterInfo; public TMP_LineInfo[] lineInfo; public int characterCount, lineCount, wordCount; }
 public class TMP_SelectionCaret : MaskableGraphic {}
 public static class TMP_DefaultControls { public struct Resources { public Sprite standard, background, inputField, knob, checkmark, dropdown, mask; } public static GameObject CreateInputField(Resources r)=>null; }
 public class TextMeshProUGUI : TMP_Text {}
}
