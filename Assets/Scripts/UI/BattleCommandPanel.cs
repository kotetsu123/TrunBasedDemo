using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleCommandPanel : MonoBehaviour
{
    public event Action<CommandType> OnCommandSelected;

    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private GameObject confirmHint;
    [SerializeField] private GameObject doubleClickHint;

    private void Awake()
    {
        HideImmediate();
        SetConfirmHint(false);
    }

    public void SetConfirmHint(bool visible, bool allowDoubleClick = false)
    {
        if (confirmHint == null) return;
        if (visible && doubleClickHint != null)
            doubleClickHint.SetActive(allowDoubleClick);
        confirmHint.SetActive(visible);
    }

    public void Show()
    {
        SetConfirmHint(false);
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
    }
    public void Hide()
    {
        SetConfirmHint(false);
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
    private void HideImmediate()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
    public void OnClickAttack()
    {
        SelectCommand(CommandType.Attack);
    }
    public void OnClickSkill()
    {
        SelectCommand(CommandType.Skill);
    }
    public void OnClickItem()
    {
        SelectCommand(CommandType.Item);
    }
    public void OnClickRun()
    {
        SelectCommand(CommandType.Run);
    }

    private void SelectCommand(CommandType command)
    {
        if (TutorialPanelController.IsTutorialActive)
            return;

        OnCommandSelected?.Invoke(command);
    }
   
}
