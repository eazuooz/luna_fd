using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Buff
{


    private EBuffType mBuffType;
    private float mBuffLeftTime;
    private bool mbIsBlinking = false;
    private GameObject mIconObject = null;

    public Buff(EBuffType info, float time)
    {
        mBuffType = info;
        mBuffLeftTime = time;
    }

    public EBuffType BuffType
    {
        get
        {
            return mBuffType;
        }
        set
        {
            mBuffType = value;
        }
    }
    public float BuffLeftTime
    {
        get
        {
            return mBuffLeftTime;
        }
        set
        {
            mBuffLeftTime = value;
        }
    }
    public bool IsBlinking
    {
        get
        {
            return mbIsBlinking;
        }
        set
        {
            mbIsBlinking = value;
        }
    }
    public GameObject IconObject
    {
        get
        {
            return mIconObject;
        }
        set
        {
            mIconObject = value;
        }
    }
}


