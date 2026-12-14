using System;
using System.Collections.Generic;
using UnityEditor;
using Object = UnityEngine.Object;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Writes private <c>[SerializeField]</c> fields the same way the Inspector does, so
    /// runtime classes don't need editor-only setters. Unknown field names throw immediately,
    /// which makes a renamed field fail the build instead of silently leaving a null.
    /// </summary>
    internal static class SerializedFields
    {
        public static void Edit(Object target, Action<SerializedObject> edit)
        {
            var serializedObject = new SerializedObject(target);
            edit(serializedObject);
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        public static SerializedProperty Find(SerializedObject serializedObject, string fieldName)
        {
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            if (property == null)
            {
                throw new InvalidOperationException(
                    $"{serializedObject.targetObject.GetType().Name} has no serialized field '{fieldName}'.");
            }

            return property;
        }

        public static SerializedProperty FindRelative(SerializedProperty parent, string fieldName)
        {
            SerializedProperty property = parent.FindPropertyRelative(fieldName);
            if (property == null)
            {
                throw new InvalidOperationException($"{parent.propertyPath} has no serialized field '{fieldName}'.");
            }

            return property;
        }

        public static void SetReference(SerializedObject serializedObject, string fieldName, Object value)
        {
            Find(serializedObject, fieldName).objectReferenceValue = value;
        }

        public static void SetReferences<T>(SerializedObject serializedObject, string fieldName, IReadOnlyList<T> values)
            where T : Object
        {
            SerializedProperty array = Find(serializedObject, fieldName);
            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }
    }
}
