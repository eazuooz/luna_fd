using UnityEngine;
using UnityEngine.UI;

/// <summary>Cooldown label binding; the owning UI form supplies its current value.</summary>
public sealed class PlayerSkillCoolChecker : MonoBehaviour
{
    private Text mLabel;
    private int mRemaining;
    public int skillCooltime
    {
        get => mRemaining;
        set
        {
            mRemaining = Mathf.Max(0, value);
            if (mLabel == null)
            {
                Transform child = transform.Find("SkillCool");
                if (child != null)
                {
                    mLabel = child.GetComponent<Text>();
                }
            }
            if (mLabel != null)
            {
                mLabel.text = mRemaining == 0 ? string.Empty : mRemaining.ToString();
            }
        }
    }
}
