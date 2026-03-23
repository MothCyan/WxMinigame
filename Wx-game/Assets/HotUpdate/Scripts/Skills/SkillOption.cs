using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillOption : MonoBehaviour
{
    public SkillData skillData;
    public Button BtnSkill;
    public TextMeshProUGUI TextName;
    public TextMeshProUGUI TextDescription;
    public Image Icon;
    public void Init()
    {
        TextName.text = skillData.name;
        TextDescription.text = skillData.description;
        Icon.sprite = skillData.icon;
        BtnSkill.onClick.AddListener(() => 
          SkillManager.Instance.EnableSkill(skillData));
    }

   
}
