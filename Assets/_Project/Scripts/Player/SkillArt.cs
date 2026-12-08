using UnityEngine;

public class SkillArt : ScriptableObject
{
    public Sprite[] bowDraw;
    public Sprite[] bowRelease;
    public Sprite[] bowWindDraw;
    public Sprite[] bowWindRelease;
    public Sprite[] arrow;
    public Sprite[] arrowWind;
    public Sprite[] shieldIdle;
    public Sprite[] shieldBreak;
    public Sprite[] shieldForm;
    public Sprite[] orbWater;
    public Sprite[] orbEarth;
    public Sprite[] orbWind;
    public Sprite[] orbFire;
    public Sprite[] earthBurst;
    public Sprite[] windBurst;
    public Sprite[] flame;
    public Sprite[] ignite;

    static SkillArt instance;
    public static SkillArt I
    {
        get
        {
            if (instance == null) instance = Resources.Load<SkillArt>("SkillArt");
            return instance;
        }
    }

    public Sprite[] Orb(int element) => element == 0 ? orbWater : element == 1 ? orbEarth : element == 2 ? orbWind : orbFire;

    public static Sprite Frame(Sprite[] frames, float time, float fps) => frames[Mathf.Abs((int)(time * fps)) % frames.Length];
}
