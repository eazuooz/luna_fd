using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luna.Gameplay;
using UnityEngine.UI;

public class UIStageText : UILuna
{

    private Image mTitleImage;
    private Text mTitleText;
    private float mTime;

    private readonly GameObject mPlayer;



    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);


        mTitleImage = gameObject.transform.Find("TitleImage").gameObject.GetComponent<Image>();
        mTitleText = gameObject.transform.Find("TitleText").gameObject.GetComponent<Text>();


        GameObject staegeObj = GameObject.FindGameObjectWithTag("Stage");

        mTitleText.text
            += "악목의 성 " + LunaSession.Current.CurrentStageLevelString();
    }



    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
        titleImageProcess();


    }



    protected override void OnClose(bool bShutdown, object userData)
    {
        try
        {
        }
        finally { base.OnClose(bShutdown, userData); }
    }

    private void titleImageProcess()
    {
        if (mTime > 1)
        {
            return;
        }

        mTime += Time.deltaTime * 0.002f;

        mTitleImage.color = new Color(mTitleImage.color.r, mTitleImage.color.g, mTitleImage.color.b,
            mTitleImage.color.a - mTime);

        mTitleText.color = new Color(mTitleText.color.r, mTitleText.color.g, mTitleText.color.b,
            mTitleText.color.a - mTime);
    }




}
