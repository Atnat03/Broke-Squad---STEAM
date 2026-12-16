#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace Gameplay.Items
{
    [CustomEditor(typeof(SO_Item))]
    public class CustomSO_Item : Editor
    {
        private SerializedProperty _id;
        private SerializedProperty _itemName;
        private SerializedProperty _visualPrefabLocal;
        private SerializedProperty _visualPrefabRemote;
        private SerializedProperty _pickUpPrefab;
        private SerializedProperty _icon;
        private SerializedProperty _offset;
        private SerializedProperty _tooltip;
        private SerializedProperty _weight;
        private SerializedProperty _offsetRotDrop;
        private SerializedProperty _firstActions;
        private SerializedProperty _secondActions;
        private SerializedProperty _passif;
        private SerializedProperty _alreadyOnVision;
        private SerializedProperty _visionColor;
        private SerializedProperty _showPingOnVision;
        
        private readonly Color _itemColor = new Color(0.1f, 0.3f, 0.2f); 
        private readonly Color _visualColor = new Color(0.3f, 0.25f, 0.15f); 
        private readonly Color _firstActionColor = new Color(0.1f, 0.2f, 0.25f); 
        private readonly Color _secondActionColor = new Color(0.3f, 0.15f, 0.15f); 
        private readonly Color _passifColor = new Color(0.25f, 0.1f, 0.2f);
        
        private Sprite _lastIcon;
        
        private void OnEnable()
        {
            _itemName = serializedObject.FindProperty(nameof(SO_Item.ItemName));
            _visualPrefabLocal = serializedObject.FindProperty(nameof(SO_Item.VisualPrefabLocal));
            _visualPrefabRemote = serializedObject.FindProperty(nameof(SO_Item.VisualPrefabRemote));
            _pickUpPrefab = serializedObject.FindProperty(nameof(SO_Item.PickupPrefab));
            _icon = serializedObject.FindProperty(nameof(SO_Item.Icon));
            _offset = serializedObject.FindProperty(nameof(SO_Item.OffsetInHand));
            _tooltip = serializedObject.FindProperty(nameof(SO_Item.TooltipInHand));
            _weight = serializedObject.FindProperty(nameof(SO_Item.Weight));
            _visionColor = serializedObject.FindProperty(nameof(SO_Item.VisionColor));
            _offsetRotDrop = serializedObject.FindProperty(nameof(SO_Item.OffsetRotationDrop));
            _firstActions = serializedObject.FindProperty(nameof(SO_Item.FirstActionList));
            _secondActions = serializedObject.FindProperty(nameof(SO_Item.SecondActionList));
            _alreadyOnVision = serializedObject.FindProperty(nameof(SO_Item.AlreadyOnVision));
            _passif = serializedObject.FindProperty(nameof(SO_Item.PassifList));
            _showPingOnVision = serializedObject.FindProperty(nameof(SO_Item.ShowPingOnVision));
            
            UpdateAssetIcon(true);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            
            //Settings
            BeginSection(_itemColor);
            
            EditorGUILayout.LabelField("Item", EditorStyles.boldLabel);
            
            EditorGUILayout.PropertyField(_itemName);
            EditorGUILayout.PropertyField(_icon);
            EditorGUILayout.PropertyField(_tooltip);
            EditorGUILayout.PropertyField(_weight);
            EditorGUILayout.PropertyField(_alreadyOnVision);
            EditorGUILayout.PropertyField(_visionColor);
            EditorGUILayout.PropertyField(_showPingOnVision);
            EndSection();
            
            //Visuels
            BeginSection(_visualColor);
            EditorGUILayout.LabelField("Visual", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_visualPrefabLocal);
            EditorGUILayout.PropertyField(_visualPrefabRemote);
            EditorGUILayout.PropertyField(_pickUpPrefab);
            EditorGUILayout.PropertyField(_offset);
            EditorGUILayout.PropertyField(_offsetRotDrop);
            EndSection();
            
            EditorGUILayout.Space(4);
            
            //First action
            BeginSection(_firstActionColor);
            EditorGUILayout.LabelField("First Actions", EditorStyles.boldLabel);
            SerializeReferenceListDrawer.Draw(_firstActions, typeof(IFirstAction), "First Actions");
            EndSection();
            
            //Second Action
            BeginSection(_secondActionColor);
            EditorGUILayout.LabelField("Second Actions", EditorStyles.boldLabel);
            SerializeReferenceListDrawer.Draw(_secondActions, typeof(ISecondAction), "Second Actions");
            EndSection();
            
                        
            //Passif
            BeginSection(_passifColor);
            EditorGUILayout.LabelField("Passif", EditorStyles.boldLabel);
            SerializeReferenceListDrawer.Draw(_passif, typeof(IPassif), "Passif");
            EndSection();
            
            bool changed = serializedObject.ApplyModifiedProperties();

            if (changed)
                UpdateAssetIcon();
        }

        private void BeginSection(Color color)
        {
            EditorGUILayout.Space(4);

            Rect rect = EditorGUILayout.BeginVertical();

            rect.x -= 4;
            rect.width += 8;
            
            EditorGUI.DrawRect(rect, color);
            
            GUILayout.Space(4);
        }

        private void EndSection()
        {
            EditorGUILayout.Space(4);

            EditorGUILayout.EndVertical();
            
            EditorGUILayout.Space(4);
        }
        
        private void UpdateAssetIcon(bool force = false)
        {
            if (_icon == null)
                return;

            Sprite sprite = _icon.objectReferenceValue as Sprite;

            if (!force && sprite == _lastIcon)
                return;

            _lastIcon = sprite;

            Texture2D texture = sprite != null ? sprite.texture : null;

            EditorGUIUtility.SetIconForObject(target, texture);

            EditorApplication.RepaintProjectWindow();
        }
    }
}

#endif