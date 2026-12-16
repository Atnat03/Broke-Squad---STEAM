using System.Collections.Generic;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DarkRoomZone : MonoBehaviour
{
    [SerializeField] private RenderingLayerMask blackoutMask;
    [SerializeField] private string pseudoObjectName = "Pseudo";
    [SerializeField] private Color darkColor = Color.black;
    [SerializeField] private Color normalColor = Color.white;

    private readonly Dictionary<Transform, int> playersInside = new Dictionary<Transform, int>();

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        var sw = other.GetComponentInParent<LightLayerSwitcher>();
        if (sw != null) sw.EnterDark(blackoutMask.value);

        var player = GetPlayerRoot(other);
        if (player == null)
        {
            return;
        }

        playersInside.TryGetValue(player, out int count);
        playersInside[player] = count + 1;

        if (count == 0) SetPseudoColor(player, darkColor);
    }

    private void OnTriggerExit(Collider other)
    {
        var sw = other.GetComponentInParent<LightLayerSwitcher>();
        if (sw != null) sw.ExitDark();

        var player = GetPlayerRoot(other);
        if (player == null) return;

        if (!playersInside.TryGetValue(player, out int count))
        {
            return;
        }

        count--;

        if (count <= 0)
        {
            playersInside.Remove(player);
            SetPseudoColor(player, normalColor);
        }
        else
        {
            playersInside[player] = count;
        }
    }

    [SerializeField] private string playerLayerName = "Player";

    private Transform GetPlayerRoot(Collider other)
    {
        int playerLayer = LayerMask.NameToLayer(playerLayerName);
        Transform found = null;
        Transform t = other.transform;

        while (t != null)
        {
            if (t.gameObject.layer == playerLayer) found = t;
            t = t.parent;
        }
        return found;
    }

    private void SetPseudoColor(Transform player, Color color)
    {
        Transform pseudo = FindChildRecursive(player, pseudoObjectName);
        if (pseudo == null)
        {
            return;
        }

        var ugui = pseudo.GetComponentInChildren<TextMeshProUGUI>(true);
        if (ugui != null)
        {
            ugui.color = color;
            return;
        }

        var anyTmp = pseudo.GetComponentInChildren<TMP_Text>(true);
        if (anyTmp != null)
        {
            anyTmp.color = color;
            return;
        }
    }

    private Transform FindChildRecursive(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName) return child;
            var found = FindChildRecursive(child, childName);
            if (found != null) return found;
        }
        return null;
    }

    private string GetPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null) { t = t.parent; path = t.parent != null || true ? t.name + "/" + path : path; }
        return path;
    }
}