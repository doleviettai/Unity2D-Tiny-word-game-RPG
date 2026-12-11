using UnityEngine;

public class SkillManager : MonoBehaviour
{
    public Player_Combat combat;

    private void OnEnable()
    {
        SkillSlot.OnAbilityPointSpent += HandleAbilityPointSpent;
    }

    private void OnDisable()
    {
        SkillSlot.OnAbilityPointSpent -= HandleAbilityPointSpent;
    }

    private void HandleAbilityPointSpent(SkillSlot slot)
    {
        // Asset names are stable identifiers; skillName is translated for display.
        string skillName = slot.skillSO.name;

        if (skillName.StartsWith("MaxHealthBoost"))
        {
            StatsManager.Instance.UpdateMaxHealth(1);
        }
        else if (skillName.StartsWith("CombatUnlock"))
        {
            combat.enabled = true;
        }
        else
        {
            Debug.LogWarning("Unknown skill: " + skillName);
        }
    }
}