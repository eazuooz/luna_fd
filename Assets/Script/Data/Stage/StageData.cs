using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(fileName = "StageData", menuName = "Scriptable Object Asset/StageData")]
public class StageData : ScriptableObject
{
    [UnityEngine.Serialization.FormerlySerializedAs("isClear")]
    public bool bCleared = false;
}

