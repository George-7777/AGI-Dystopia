using UnityEditor;
using UnityEngine;

// нужен для удобного редактирования SoundLibrary
[CustomPropertyDrawer(typeof(SoundClipDictionary.SoundPair))]
public class SoundPairDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        float spacing = 6f;
        float halfWidth = (position.width - spacing) * 0.5f;

        Rect keyRect = new Rect(position.x, position.y, halfWidth, EditorGUIUtility.singleLineHeight);
        Rect valueRect = new Rect(position.x + halfWidth + spacing, position.y, halfWidth, EditorGUIUtility.singleLineHeight);

        EditorGUI.PropertyField(keyRect, property.FindPropertyRelative("key"), GUIContent.none);
        EditorGUI.PropertyField(valueRect, property.FindPropertyRelative("value"), GUIContent.none);

        EditorGUI.EndProperty();
    }
}


[CustomPropertyDrawer(typeof(SoundClipDictionary))]
public class SoundClipDictionaryDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        SerializedProperty listProp = property.FindPropertyRelative("dict");
        EditorGUI.PropertyField(position, listProp, label, true);
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        SerializedProperty listProp = property.FindPropertyRelative("dict");
        return EditorGUI.GetPropertyHeight(listProp, label, true);
    }
}