using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central registry mapping weaponId -> WeaponDefinition25D and outfitId -> OutfitDefinition25D.
/// Add any future weapons, armors, or costumes to this database (no edits needed in PlayerSpriteAnimator25D!).
/// Create via: Right-click -> Create -> Fantasia -> Equipment -> Equipment Database.
/// </summary>
[CreateAssetMenu(fileName = "EquipmentDatabase", menuName = "Fantasia/Equipment/Equipment Database")]
public class EquipmentDatabase25D : ScriptableObject
{
    [Header("Weapons")]
    public List<WeaponDefinition25D> weapons = new List<WeaponDefinition25D>();

    [Header("Outfits & Armor")]
    public List<OutfitDefinition25D> outfits = new List<OutfitDefinition25D>();

    private Dictionary<string, WeaponDefinition25D> _weaponLookup;
    private Dictionary<string, OutfitDefinition25D> _outfitLookup;

    private void OnEnable()
    {
        RebuildCache();
    }

    public void RebuildCache()
    {
        _weaponLookup = new Dictionary<string, WeaponDefinition25D>();
        if (weapons != null)
        {
            for (int i = 0; i < weapons.Count; i++)
            {
                WeaponDefinition25D w = weapons[i];
                if (w != null && !string.IsNullOrEmpty(w.weaponId))
                    _weaponLookup[w.weaponId] = w;
            }
        }

        _outfitLookup = new Dictionary<string, OutfitDefinition25D>();
        if (outfits != null)
        {
            for (int i = 0; i < outfits.Count; i++)
            {
                OutfitDefinition25D o = outfits[i];
                if (o != null && !string.IsNullOrEmpty(o.outfitId))
                    _outfitLookup[o.outfitId] = o;
            }
        }
    }

    public WeaponDefinition25D GetWeapon(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (_weaponLookup == null) RebuildCache();
        _weaponLookup.TryGetValue(id, out WeaponDefinition25D def);
        return def;
    }

    public OutfitDefinition25D GetOutfit(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (_outfitLookup == null) RebuildCache();
        _outfitLookup.TryGetValue(id, out OutfitDefinition25D def);
        return def;
    }
}
