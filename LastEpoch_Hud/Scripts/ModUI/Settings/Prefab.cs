using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LastEpoch_Hud.Scripts.ModUI.Settings;

// Prefab interaction: element lookups, event binding, and hierarchy traversal.
// IL2CPP: Never replace event objects or call AddListener in managed IL2CPP code;
// poll UI state/clicks manually via Prefab.Tick().
public static class Prefab
{
    private sealed class BoundButton
    {
        public Button Button;
        public Action Action;
    }

    private sealed class BoundToggle
    {
        public Toggle Toggle;
        public Action<bool> Action;
        public bool LastIsOn;
    }

    private sealed class BoundDropdown
    {
        public Dropdown Dropdown;
        public Action<int> Action;
        public int LastValue;
    }

    private static readonly List<BoundButton> _boundButtons = new List<BoundButton>();
    private static readonly List<BoundToggle> _boundToggles = new List<BoundToggle>();
    private static readonly List<BoundDropdown> _boundDropdowns = new List<BoundDropdown>();
    private static GameObject _lastSelectedButtonObject;

    public static GameObject Child(GameObject parent, string name)
    {
        if (parent == null)
            return null;
        for (int i = 0; i < parent.transform.childCount; i++)
        {
            var child = parent.transform.GetChild(i).gameObject;
            if (child.name == name)
                return child;
        }
        return null;
    }

    public static T Component<T>(GameObject parent, string panelName, string childName)
        where T : Component
    {
        var panel = Child(parent, panelName);
        if (panel == null)
            return null;
        var obj = Child(panel, childName);
        if (obj == null)
            return null;
        return obj.GetComponent<T>();
    }

    // Walk a slash-separated child path: "Panel/Title/OnOff" -> root.Panel.Title.OnOff
    public static GameObject ChildPath(GameObject parent, string path)
    {
        if (parent == null || string.IsNullOrEmpty(path))
            return null;
        var current = parent;
        foreach (var segment in path.Split('/'))
        {
            if (string.IsNullOrEmpty(segment))
                continue;
            current = Child(current, segment);
            if (current == null)
                return null;
        }
        return current;
    }

    public static T ComponentAtPath<T>(GameObject parent, string path)
        where T : Component
    {
        var go = ChildPath(parent, path);
        return go == null ? null : go.GetComponent<T>();
    }

    // Navigate: parent -> panel -> content -> "Viewport" -> "Content"
    public static GameObject ViewportContent(
        GameObject parent,
        string panelName,
        string contentName
    )
    {
        var panel = Child(parent, panelName);
        if (panel == null)
            return null;
        var content = Child(panel, contentName);
        if (content == null)
            return null;
        var viewport = Child(content, "Viewport");
        if (viewport == null)
            return null;
        return Child(viewport, "Content");
    }

    // Find text label in multiple locations (prefab layouts vary).
    public static Text FindText(GameObject parent, string panelName, string toggleName)
    {
        var panel = Child(parent, panelName);
        if (panel == null)
            return null;

        var toggle = Child(panel, toggleName);
        if (toggle != null)
        {
            var text = Child(toggle, "Value");
            if (text != null)
                return text.GetComponent<Text>();
            text = Child(toggle, "Label");
            if (text != null)
                return text.GetComponent<Text>();
        }

        var directText = Child(panel, "Value");
        return directText != null ? directText.GetComponent<Text>() : null;
    }

    // Finds the user-visible "Label" Text child of a toggle (NOT the "Value" numeric display).
    // Used by the setting label application path -- we want to update the setting's name label,
    // not the displayed numeric value of a slider.
    public static Text FindLabel(GameObject parent, string panelName, string toggleName)
    {
        var panel = Child(parent, panelName);
        if (panel == null)
            return null;
        var toggle = Child(panel, toggleName);
        if (toggle == null)
            return null;
        var label = Child(toggle, "Label");
        return label != null ? label.GetComponent<Text>() : null;
    }

    // Applies a label string to a Text component, translating via the mod's active locale
    // dictionary when an entry exists. Falls back to the English input when the dictionary
    // is unloaded or the key is missing.
    public static void ApplyLabel(Text text, string englishLabel)
    {
        if (text == null || string.IsNullOrEmpty(englishLabel))
            return;
        string canonical = Locales.CanonicalKey(englishLabel);
        LocaleRegistry.Register(text, canonical);
        if (Locales.TryGetTranslation(canonical, out string translated))
            text.text = translated;
        else
            text.text = canonical;
    }

    // Navigate: parent -> panel -> "Title" -> toggleName (for master toggles)
    public static Toggle ToggleInTitle(
        GameObject parent,
        string panelName,
        string toggleName,
        bool activate = false
    )
    {
        var panel = Child(parent, panelName);
        if (panel == null)
            return null;
        var title = Child(panel, "Title");
        if (title == null)
            return null;
        var obj = Child(title, toggleName);
        if (obj == null)
            return null;
        if (activate)
            obj.SetActive(true);
        return obj.GetComponent<Toggle>();
    }

    // Event binding without UnityEvent / UnityAction in IL2CPP.

    public static void BindButton(Button btn, Action action)
    {
        if (btn.IsNullOrDestroyed() || action == null)
            return;

        for (int i = 0; i < _boundButtons.Count; i++)
        {
            if (!_boundButtons[i].Button.IsNullOrDestroyed() && _boundButtons[i].Button == btn)
            {
                _boundButtons[i].Action = action;
                return;
            }
        }

        _boundButtons.Add(new BoundButton { Button = btn, Action = action });
    }

    public static void BindToggle(Toggle toggle, Action<bool> action)
    {
        if (toggle.IsNullOrDestroyed() || action == null)
            return;

        for (int i = 0; i < _boundToggles.Count; i++)
        {
            if (!_boundToggles[i].Toggle.IsNullOrDestroyed() && _boundToggles[i].Toggle == toggle)
            {
                _boundToggles[i].Action = action;
                _boundToggles[i].LastIsOn = toggle.isOn;
                return;
            }
        }

        _boundToggles.Add(new BoundToggle
        {
            Toggle = toggle,
            Action = action,
            LastIsOn = toggle.isOn
        });
    }

    public static void BindDropdown(Dropdown dropdown, Action<int> action)
    {
        if (dropdown.IsNullOrDestroyed() || action == null)
            return;

        for (int i = 0; i < _boundDropdowns.Count; i++)
        {
            if (!_boundDropdowns[i].Dropdown.IsNullOrDestroyed() && _boundDropdowns[i].Dropdown == dropdown)
            {
                _boundDropdowns[i].Action = action;
                _boundDropdowns[i].LastValue = dropdown.value;
                return;
            }
        }

        _boundDropdowns.Add(new BoundDropdown
        {
            Dropdown = dropdown,
            Action = action,
            LastValue = dropdown.value
        });
    }

    public static void Tick()
    {
        var events = EventSystem.current;
        bool mouseDown = Input.GetMouseButtonDown(0);
        Vector2 mousePos = mouseDown ? (Vector2)Input.mousePosition : Vector2.zero;

        if (mouseDown && _boundButtons.Count > 0)
        {
            for (int i = 0; i < _boundButtons.Count; i++)
            {
                var b = _boundButtons[i];
                if (b.Button.IsNullOrDestroyed() || !b.Button.interactable)
                    continue;
                var go = b.Button.gameObject;
                if (!go.activeInHierarchy)
                    continue;
                var rect = go.GetComponent<RectTransform>();
                if (rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, mousePos, null))
                {
                    if (!events.IsNullOrDestroyed())
                        events.SetSelectedGameObject(null);
                    _lastSelectedButtonObject = null;
                    b.Action?.Invoke();
                    break;
                }
            }
        }

        if (!events.IsNullOrDestroyed() && _boundButtons.Count > 0)
        {
            var selected = events.currentSelectedGameObject;
            if (selected != _lastSelectedButtonObject)
            {
                _lastSelectedButtonObject = selected;
                if (!selected.IsNullOrDestroyed())
                {
                    for (int i = 0; i < _boundButtons.Count; i++)
                    {
                        var b = _boundButtons[i];
                        if (!b.Button.IsNullOrDestroyed() && b.Button.gameObject == selected)
                        {
                            events.SetSelectedGameObject(null);
                            _lastSelectedButtonObject = null;
                            b.Action?.Invoke();
                            break;
                        }
                    }
                }
            }
        }

        for (int i = 0; i < _boundToggles.Count; i++)
        {
            var t = _boundToggles[i];
            if (t.Toggle.IsNullOrDestroyed())
                continue;
            bool current = t.Toggle.isOn;
            if (current != t.LastIsOn)
            {
                t.LastIsOn = current;
                t.Action?.Invoke(current);
            }
        }

        for (int i = 0; i < _boundDropdowns.Count; i++)
        {
            var d = _boundDropdowns[i];
            if (d.Dropdown.IsNullOrDestroyed())
                continue;
            int current = d.Dropdown.value;
            if (current != d.LastValue)
            {
                d.LastValue = current;
                d.Action?.Invoke(current);
            }
        }
    }

    // Sliders use SliderHook (Harmony) -- AddListener doesn't fire in IL2CPP.

    public static void ForEachDescendant(GameObject root, Action<GameObject> visitor)
    {
        for (int i = 0; i < root.transform.childCount; i++)
        {
            var child = root.transform.GetChild(i).gameObject;
            visitor(child);
            ForEachDescendant(child, visitor);
        }
    }

    public static void ReplaceAllText(GameObject root)
    {
        LocaleRegistry.RefreshTree(root);
    }
}