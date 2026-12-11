namespace ModTools.UI
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    public struct MultiSelectItem
    {
        public bool Selected;
        public string Name;
        public object Value;
    }

    public static class GUIMultiSelectComboBox
    {
        private const string ExpandDownButtonText = " ▼ ";
        private static MultiPopupWindow popupWindow;
        internal static bool PopupActive => popupWindow != null && !popupWindow.Closed;

        public static MultiSelectItem[] DropDown(MultiSelectItem[] items, string value, string callerId)
            => DropDown(items, value, callerId, out _, false);

        internal static MultiSelectItem[] DropDown(MultiSelectItem[] items, string value, string callerId,
            out MultiSelectItem[] edits, bool scene = true, GUIControls.FlagInfo flags = null, ulong mask = 0)
        {
            edits = null;
            if (items == null || items.Length == 0)
            {
                return items;
            }

            if (popupWindow != null && callerId == popupWindow.OwnerId && popupWindow.AcceptsCaller(scene))
            {
                items = popupWindow.GetItemsAndClose(out edits);
                flags = null; // Preserve the individual alias states in these rows.
                if (!popupWindow)
                    popupWindow = null;
            }

            var popupSize = GetPopupDimensions(items, value);

            GUILayout.Box(value, GUILayout.Width(popupSize.x));
            var popupPosition = GUIUtility.GUIToScreenPoint(GUILayoutUtility.GetLastRect().position / UIScaler.UIScale) ;
            if (GUILayout.Button(ExpandDownButtonText, GUILayout.Width(24f)))
            {
                var owner = scene ? MainWindow.Instance?.SceneExplorer : null;
                if ((!scene || owner != null) && EnsurePopupWindow())
                    popupWindow.Show(callerId, flags == null ? items : flags.SelectedRows(mask), popupPosition, popupSize, owner);
            }

            return items;
        }

        internal static void CloseScenePopup(GUIWindow owner)
        {
            if (popupWindow != null && ReferenceEquals(popupWindow.SceneOwner, owner))
            {
                popupWindow.Close();
                popupWindow = null;
            }
        }

        private static bool EnsurePopupWindow()
        {
            if (popupWindow != null)
            {
                return true;
            }

            var modTools = GameObject.FindObjectOfType<MainWindow>();
            if (modTools == null)
            {
                return false;
            }

            var existing = modTools.GetComponent<MultiPopupWindow>();
            if (existing == null || existing.Closed)
            {
                popupWindow = modTools.gameObject.AddComponent<MultiPopupWindow>();
            }

            return popupWindow != null;
        }

        private static Vector2 GetPopupDimensions(MultiSelectItem[] items, string value)
        {
            var content = new GUIContent(value);
            float width = GUI.skin.button.CalcSize(content).x;
            float height = 0;

            foreach(var item in items)
            {
                content.text = item.Name;
                var itemSize = GUI.skin.button.CalcSize(content);
                if (itemSize.x > width)
                {
                    width = itemSize.x;
                }

                height += itemSize.y;
            }

            return new Vector2(width + 60, height + 36);
        }

        public static void MultiSelectList(MultiSelectItem[] items)
            => MultiSelectList(items, null);

        private static void MultiSelectList(MultiSelectItem[] items, List<MultiSelectItem> edits)
        {
            if (items == null)
                throw new ArgumentNullException(nameof(items));

            GUILayout.BeginVertical();

            for (int i = 0; i < items.Length; ++i)
            {
                ref var item = ref items[i];
                bool selected = GUILayout.Toggle(item.Selected, item.Name);
                if (selected != item.Selected)
                {
                    item.Selected = selected;
                    if (edits != null)
                    {
                        bool otherSelected = false;
                        for (int j = 0; j < items.Length && !otherSelected; ++j)
                        {
                            otherSelected = j != i && items[j].Selected && object.Equals(items[j].Value, item.Value);
                        }
                        if (!otherSelected)
                            edits.Add(item);
                    }
                }
            }

            GUILayout.EndVertical();
        }

        private sealed class MultiPopupWindow : MonoBehaviour, IUIObject, IGameObject
        {
            private const float MaxPopupHeight = 400f;

            private static readonly GUIStyle WindowStyle = CreateWindowStyle();

            private readonly int popupWindowId = GUIUtility.GetControlID(FocusType.Passive);
            private readonly GUIStyle style;

            private Vector2 popupScrollPosition = Vector2.zero;

            private Rect popupRect;
            private bool readyToClose;

            private MultiSelectItem[] popupItems;
            private List<MultiSelectItem> pendingEdits;

            public MultiPopupWindow()
            {
                style = CreateStyle();
            }

            public string OwnerId { get; private set; }

            public GUIWindow SceneOwner { get; private set; }
            public bool Closed => popupItems == null;

            public bool AcceptsCaller(bool scene)
            {
                if (!scene)
                    return ReferenceEquals(SceneOwner, null);
                return GUI.enabled && SceneOwner != null && ReferenceEquals(SceneOwner, MainWindow.Instance?.SceneExplorer);
            }

            public void Show(string ownerId, MultiSelectItem[] items, Vector2 position, Vector2 popupSize, GUIWindow sceneOwner)
            {
                OwnerId = ownerId;
                popupItems = items;
                if (!ReferenceEquals(sceneOwner, null) || pendingEdits != null)
                    readyToClose = false;
                SceneOwner = sceneOwner;
                if (ReferenceEquals(sceneOwner, null))
                    pendingEdits = null;
                else if (pendingEdits == null)
                    pendingEdits = new List<MultiSelectItem>();
                else if (pendingEdits.Count != 0)
                    pendingEdits.Clear();
                popupRect = new Rect(position, new Vector2(popupSize.x, Mathf.Min(MaxPopupHeight, popupSize.y)));
                popupScrollPosition = default;
            }

            public void OnGUI()
            {
                if (OwnerId != null) {
                    var matrix0 = GUI.matrix;
                    GUI.matrix = UIScaler.ScaleMatrix;
                    GUI.ModalWindow(popupWindowId, popupRect, WindowFunction, string.Empty, WindowStyle);
                    GUI.matrix = matrix0;
                }
            }

            public void Update()
            {
                if (OwnerId == null)
                {
                    return;
                }

                bool clicked = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
                if (clicked)
                {
                    var mousePos = UIScaler.MousePosition;
                    if (!popupRect.Contains(mousePos))
                        readyToClose = true;
                }
            }

            private static GUIStyle CreateStyle()
            {
                var result = new GUIStyle(GUI.skin.label);
                result.hover.textColor = Color.yellow;
                var t = new Texture2D(1, 1);
                t.SetPixel(0, 0, default);
                t.Apply();
                result.hover.background = t;
                result.font = GUI.skin.font;

                return result;
            }

            private static GUIStyle CreateWindowStyle()
            {
                var background = new Texture2D(16, 16, TextureFormat.RGBA32, mipmap: false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                };

                for (var x = 0; x < background.width; x++)
                {
                    for (var y = 0; y < background.height; y++)
                    {
                        if (x == 0 || x == background.width - 1 || y == 0 || y == background.height - 1)
                        {
                            background.SetPixel(x, y, new Color(0, 0, 0, 1));
                        }
                        else
                        {
                            background.SetPixel(x, y, new Color(0.05f, 0.05f, 0.05f, 0.95f));
                        }
                    }
                }

                background.Apply();

                var result = new GUIStyle(GUI.skin.window);
                result.normal.background = background;
                result.onNormal.background = background;
                result.border.top = result.border.bottom;
                result.padding.top = result.padding.bottom;

                return result;
            }

            private void WindowFunction(int windowId)
            {
                if (OwnerId == null)
                    return;

                popupScrollPosition = GUILayout.BeginScrollView(popupScrollPosition, false, false);

                MultiSelectList(popupItems, pendingEdits);

                GUILayout.EndScrollView();
            }

            public MultiSelectItem[] GetItemsAndClose(out MultiSelectItem[] edits)
            {
                edits = null;
                if (pendingEdits != null && pendingEdits.Count != 0)
                {
                    edits = pendingEdits.ToArray();
                    pendingEdits.Clear();
                }
                var ret = popupItems;
                if (readyToClose)
                    Close();
                return ret;
            }

            public void Close()
            {
                OwnerId = null;
                popupItems = null;
                pendingEdits = null;
                SceneOwner = null;
                Destroy(this);
            }
        }
    }
}
