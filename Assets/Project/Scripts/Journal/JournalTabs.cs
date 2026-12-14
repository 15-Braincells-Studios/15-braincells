using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class JournalTabs : MonoBehaviour
{
    public GameObject objective;
    public GameObject inventory;
    public GameObject clues;
    public GameObject conversation;
    public GameObject bookmarks;
    public GameObject suspects;

    public Image objectiveTabImage;
    public Image inventoryTabImage;
    public Image cluesTabImage;
    public Image conversationTabImage;
    public Image bookmarksTabImage;
    public Image suspectsTabImage;
    
    [Header("Controller Navigation")]
    [SerializeField] private MenuNavigation menuNavigation;

    [SerializeField] private GameObject objectiveButton;
    [SerializeField] private GameObject inventoryButton;
    [SerializeField] private GameObject cluesButton;
    [SerializeField] private GameObject conversationButton;
    [SerializeField] private GameObject bookmarksButton;
    [SerializeField] private GameObject suspectsButton;
    [Header("Tab Positions")]
    public float normalX = -760;
    public float objectiveX = -920;
    public float conversationX = -920;
    public float evidenceX = -920;
    public float suspectsX = -920;
    public float bookmarksX = -920;
    public float inventoryX = -920;
    [Header("Choosing evidence")]
    [Tooltip("How visible the tabs that can't be used are while evidence is chosen (0 = hidden, 1 = normal).")]
    [Range(0f, 1f)] public float lockedTabAlpha = 0.35f;

    private Image selectedTab;

    // While evidence is chosen for the accuse screen only the evidence, conversation and bookmark pages are useful.
    // The other tabs are greyed out and can't be clicked or hovered.
    public void SetEvidenceOnly(bool evidenceOnly)
    {
        SetTabLocked(objectiveTabImage, evidenceOnly);
        SetTabLocked(inventoryTabImage, evidenceOnly);
        SetTabLocked(suspectsTabImage, evidenceOnly);
    }

    void SetTabLocked(Image tab, bool locked)
    {
        if (tab == null) return;

        CanvasGroup group = tab.GetComponent<CanvasGroup>();
        if (group == null)
            group = tab.gameObject.AddComponent<CanvasGroup>();

        group.alpha = locked ? lockedTabAlpha : 1f;
        group.interactable = !locked;
        // Also stops the hover slide-out (EventTrigger), not just the click
        group.blocksRaycasts = !locked;

        // A tab that was hovered when it got locked would otherwise stay slid out
        if (locked && tab != selectedTab)
            SetTabPosition(tab, normalX);
    }

    private void Start()
    {
        // The accuse screen may already have opened the suspects page before this first Start
        if (selectedTab == null)
            OpenObjective();
    }
    private void OnEnable()
    {
        if (selectedTab == null)
            OpenObjective();
    }

    public void OpenObjective()
    {
        CloseAllTabs();
        objective.SetActive(true);
        UpdateTabSprites(objectiveTabImage);
        menuNavigation.SelectButton(objectiveButton);
    }

    public void OpenInventory()
    {
        CloseAllTabs();
        inventory.SetActive(true);
        UpdateTabSprites(inventoryTabImage);
        menuNavigation.SelectButton(inventoryButton);
    }

    public void OpenClues()
    {
        CloseAllTabs();
        clues.SetActive(true);
        UpdateTabSprites(cluesTabImage);
        menuNavigation.SelectButton(cluesButton);
    }

    public void OpenDialogue()
    {
        CloseAllTabs();
        conversation.SetActive(true);
        UpdateTabSprites(conversationTabImage);
        menuNavigation.SelectButton(conversationButton);
    }

    public void OpenBookmarks()
    {
        CloseAllTabs();
        bookmarks.SetActive(true);
        UpdateTabSprites(bookmarksTabImage);
        menuNavigation.SelectButton(bookmarksButton);
    }

    public void OpenSuspects()
    {
        CloseAllTabs();
        suspects.SetActive(true);
        UpdateTabSprites(suspectsTabImage);
        menuNavigation.SelectButton(suspectsButton);
    }

    void UpdateTabSprites(Image selected)
    {
        selectedTab = selected;

        Image[] tabs =
        {
            objectiveTabImage,
            inventoryTabImage,
            cluesTabImage,
            conversationTabImage,
            bookmarksTabImage,
            suspectsTabImage
        };

        float[] activePositions =
        {
            objectiveX,
            inventoryX,
            evidenceX,
            conversationX,
            bookmarksX,
            suspectsX
        };

        foreach (Image tab in tabs)
        {
            int index = System.Array.IndexOf(tabs, tab);

            if (tab == selectedTab)
                SetTabPosition(tab, activePositions[index]);
            else
                SetTabPosition(tab, normalX);
        }
    }

    void SetTabPosition(Image tab, float x)
    {
        RectTransform rect = tab.GetComponent<RectTransform>();
        Vector2 position = rect.anchoredPosition;
        position.x = x;
        rect.anchoredPosition = position;
    }

    void TabHoverEnter(Image tab)
    {
        SetTabPosition(tab, GetActiveX(tab));
    }

    void TabHoverExit(Image tab)
    {
        SetTabPosition(tab, tab == selectedTab ? GetActiveX(tab) : normalX);
    }

    float GetActiveX(Image tab)
    {
        if (tab == objectiveTabImage) return objectiveX;
        if (tab == inventoryTabImage) return inventoryX;
        if (tab == cluesTabImage) return evidenceX;
        if (tab == conversationTabImage) return conversationX;
        if (tab == bookmarksTabImage) return bookmarksX;
        if (tab == suspectsTabImage) return suspectsX;

        return normalX;
    }

    public void ObjectiveHoverEnter(BaseEventData data) => TabHoverEnter(objectiveTabImage);
    public void ObjectiveHoverExit(BaseEventData data) => TabHoverExit(objectiveTabImage);

    public void InventoryHoverEnter(BaseEventData data) => TabHoverEnter(inventoryTabImage);
    public void InventoryHoverExit(BaseEventData data) => TabHoverExit(inventoryTabImage);

    public void CluesHoverEnter(BaseEventData data) => TabHoverEnter(cluesTabImage);
    public void CluesHoverExit(BaseEventData data) => TabHoverExit(cluesTabImage);

    public void DialogueHoverEnter(BaseEventData data) => TabHoverEnter(conversationTabImage);
    public void DialogueHoverExit(BaseEventData data) => TabHoverExit(conversationTabImage);

    public void BookmarksHoverEnter(BaseEventData data) => TabHoverEnter(bookmarksTabImage);
    public void BookmarksHoverExit(BaseEventData data) => TabHoverExit(bookmarksTabImage);

    public void SuspectsHoverEnter(BaseEventData data) => TabHoverEnter(suspectsTabImage);
    public void SuspectsHoverExit(BaseEventData data) => TabHoverExit(suspectsTabImage);

    void CloseAllTabs()
    {
        objective.SetActive(false);
        inventory.SetActive(false);
        clues.SetActive(false);
        conversation.SetActive(false);
        bookmarks.SetActive(false);
        suspects.SetActive(false);
    }
    public void SelectCurrentTab()
    {
        if (selectedTab == null)
            OpenObjective();
        else if (selectedTab == objectiveTabImage)
            menuNavigation.SelectButton(objectiveButton);
        else if (selectedTab == inventoryTabImage)
            menuNavigation.SelectButton(inventoryButton);
        else if (selectedTab == cluesTabImage)
            menuNavigation.SelectButton(cluesButton);
        else if (selectedTab == conversationTabImage)
            menuNavigation.SelectButton(conversationButton);
        else if (selectedTab == bookmarksTabImage)
            menuNavigation.SelectButton(bookmarksButton);
        else if (selectedTab == suspectsTabImage)
            menuNavigation.SelectButton(suspectsButton);
    }
}