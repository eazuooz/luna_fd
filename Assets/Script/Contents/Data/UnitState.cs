using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UnitState
{
    public bool bIsSuperArmour;
    public bool bIsDamaged;
    public bool bIsAttackingTower;

    public bool bIsSkillActivaion;
    public bool bIsTargetingSkill;

    public bool bIsActionDelay;
    public bool bIsDeath;
    public bool bIsPossibleSummonState;
    public bool bIsSummonState;

    public bool bIsLobbyMove;
    public bool bIsLobbyStartMove;
    public bool bIsLobbyBackMove;

    public void InitializedUnitState(ObjectData objectData)
    {
        initializeAITypes();
        InitializeLobbyMove();
        SetTypeSuperArmour(objectData);
    }
    private void initializeAITypes()
    {
        bIsDamaged = false;
        bIsAttackingTower = false;
        bIsSkillActivaion = false;
        bIsTargetingSkill = false;
        bIsActionDelay = false;
        bIsDeath = false;
        bIsPossibleSummonState = true;
        bIsSummonState = false;
    }
    public void InitializeLobbyMove()
    {
        if (!bIsLobbyMove)
        {
            bIsLobbyMove = false;
        }

        bIsLobbyStartMove = false;
        bIsLobbyBackMove = false;
    }
    public void SetTypeSuperArmour(ObjectData objectData)
    {
        bIsSuperArmour = objectData.TypeSuperArmour;
    }
}
