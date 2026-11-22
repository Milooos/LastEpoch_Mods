using System;
using System.Collections.Generic;
using System.Globalization;
using Il2CppTMPro;
using LastEpoch_Hud.Scripts.Core.Monoliths;
using LastEpoch_Hud.Scripts.ModUI.Settings;
using LastEpoch_Hud.Scripts.ModUI.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace LastEpoch_Hud.Scripts.ModUI.Pages;

/// <summary>One editable monolith value: a label and an integer input.</summary>
internal sealed class MonolithValueRow
{
    private static readonly List<MonolithValueRow> _rows = new();

    private readonly MonolithField _field;
    private readonly GameObject _root;
    private readonly TMP_InputField _input;
    private Action<MonolithField, string> _commit;
    private bool _wasFocused;

    private MonolithValueRow(MonolithField field, GameObject root, TMP_InputField input)
    {
        _field = field;
        _root = root;
        _input = input;
    }

    public static MonolithValueRow Build(
        HudFormPage page,
        GameObject parent,
        Font font,
        MonolithField field,
        string title,
        float top,
        Action<MonolithField, string> commit
    )
    {
        GameObject root = HudElements.Node(parent, "Row_" + field);
        MonolithTimelineEditor.Place(root, 0f, 1f, top, 72f, 12f, 12f);
        Text label = HudElements.Text(root, "Label", title, font, 14, HorizontalWrapMode.Wrap);
        label.color = HudTheme.AccentBright;
        label.alignment = TextAnchor.MiddleLeft;
        MonolithTimelineEditor.Place(label.gameObject, 0f, 1f, 0f, 26f);

        TMP_InputField input = BuildValueInput(page, root);
        MonolithValueRow row = new(field, root, input);
        row.BindCommit(commit);
        _rows.Add(row);
        return row;
    }

    /// <summary>Polls active rows for Enter or focus loss without relying on UnityAction.</summary>
    public static void PollAll()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            _rows[i]?.PollCommit();
        }
    }

    public void Show(MonolithTimelineView view)
    {
        if (_root.IsNullOrDestroyed())
        {
            return;
        }

        _root.SetActive(view.Shows(_field));
        if (_input.IsNullOrDestroyed() || _input.isFocused)
        {
            return;
        }

        _input.SetTextWithoutNotify(view.ValueOf(_field).ToString(CultureInfo.InvariantCulture));
        _wasFocused = false;
    }

    private void PollCommit()
    {
        if (_root.IsNullOrDestroyed() || !_root.activeInHierarchy || _input.IsNullOrDestroyed())
        {
            _wasFocused = false;
            return;
        }

        bool focused = _input.isFocused;
        bool submitKey =
            focused
            && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter));
        bool lostFocus = _wasFocused && !focused;

        if (submitKey || lostFocus)
        {
            _commit?.Invoke(_field, _input.text ?? string.Empty);
        }

        _wasFocused = focused;
    }

    private static TMP_InputField BuildValueInput(HudFormPage page, GameObject row)
    {
        TMP_InputField input = page.BuildInput(row);
        if (input.IsNullOrDestroyed())
        {
            Main.logger_instance?.Warning("MonolithValueRow: input template missing");
            return null;
        }

        MonolithTimelineEditor.Place(input.gameObject, 0f, 1f, 32f, 32f);
        input.contentType = TMP_InputField.ContentType.IntegerNumber;
        input.characterLimit = MonolithValueRules.CharacterLimit;
        if (!input.textComponent.IsNullOrDestroyed())
        {
            input.textComponent.fontSize = HudTheme.ValueFontSize;
        }

        return input;
    }

    private void BindCommit(Action<MonolithField, string> commit)
    {
        _commit = commit;
        _wasFocused = false;
    }
}