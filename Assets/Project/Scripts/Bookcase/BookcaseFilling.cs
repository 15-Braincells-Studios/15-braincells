using System.Collections.Generic;
using UnityEngine;

public class BookcaseFilling : MonoBehaviour
{
    [System.Serializable]
    public class ShelfRow
    {
        public Transform start;
        public Transform end;
    }

    [SerializeField] private GameObject[] bookPrefabs;   // normal books only, without clues
    [SerializeField] private GameObject interactableBookPrefab;   // exactly 1 per bookcase, with clue
    [SerializeField] private ShelfRow[] rows;
    [SerializeField] private float gap;

    private void Start()
    {
        // Plan every row (no spawning yet)
        List<GameObject>[] plan = new List<GameObject>[rows.Length];
        for (int i = 0; i < rows.Length; i++)
            plan[i] = PlanRow(RowLength(rows[i]));

        // Swap one book for the red one
        AddInteractableBook(plan);

        // Spawn everything from the plan
        for (int i = 0; i < rows.Length; i++)
            SpawnRow(rows[i], plan[i]);
    }

    List<GameObject> PlanRow(float length)
    {
        List<GameObject> list = new List<GameObject>();
        float x = 0f;

        // Add books to the list, if there is enough space left add a new book
        while (true)
        {
            GameObject prefab = PickRandomBook();
            float width = GetWidth(prefab);
            if (width <= 0f || x + width > length) break;

            list.Add(prefab);
            x += width + gap;
        }

        return list;
    }

    private void AddInteractableBook(List<GameObject>[] plan)
    {
        // only rows that actually have books can get the red one
        List<int> candidates = new List<int>();
        for (int i = 0; i < plan.Length; i++)
            if (plan[i].Count > 0) candidates.Add(i);

        if (candidates.Count == 0)
        {
            Debug.LogWarning("No room for the interactable book in this bookcase!");
            return;
        }

        int rowIndex = candidates[Random.Range(0, candidates.Count)];
        List<GameObject> row = plan[rowIndex];

        int spot = Random.Range(0, row.Count);
        row[spot] = interactableBookPrefab;

        // the red book might be wider than the one it replaced:
        // remove books from the end until it fits again (never the red one)
        float length = RowLength(rows[rowIndex]);
        while (UsedLength(row) > length && row.Count > 1)
        {
            int last = row.Count - 1;
            if (row[last] == interactableBookPrefab) last--;
            row.RemoveAt(last);
        }
    }

    GameObject PickRandomBook()
    {
        return bookPrefabs[Random.Range(0, bookPrefabs.Length)];
    }

    // Spawning

    private void SpawnRow(ShelfRow row, List<GameObject> prefabs)
    {
        // Calculate the direction the books should be placed
        Vector3 direction = (row.end.position - row.start.position).normalized;
        Quaternion rotation = row.start.rotation;

        // Place the books
        float x = 0f;
        foreach (GameObject prefab in prefabs)
        {
            float width = GetWidth(prefab);
            Vector3 pos = row.start.position + direction * (x + width / 2f);

            GameObject book = Instantiate(prefab, pos, rotation, row.start);
            AlignBook(book, row, direction, pos);

            x += width + gap;
        }
    }

    private void AlignBook(GameObject book, ShelfRow row, Vector3 direction, Vector3 plannedCenter)
    {
        Renderer rend = book.GetComponentInChildren<Renderer>();
        if (rend == null) return;
        Bounds b = rend.bounds;

        // middle of the book onto its planned spot along the row
        // (the book models have their pivot on one side, not in the middle)
        float along = Vector3.Dot(plannedCenter - b.center, direction);
        Vector3 center = b.center + direction * along;

        // bottom of the book onto the shelf
        float up = row.start.position.y - b.min.y;

        // front of the book onto the marker line
        Vector3 outward = -row.start.forward; // flip the sign if the wrong side lines up
        Vector3 absOut = new Vector3(Mathf.Abs(outward.x), Mathf.Abs(outward.y), Mathf.Abs(outward.z));
        float half = Vector3.Dot(b.extents, absOut);
        float bookFront = Vector3.Dot(center, outward) + half;
        float lineFront = Vector3.Dot(row.start.position, outward);

        book.transform.position += direction * along + Vector3.up * up + outward * (lineFront - bookFront);
    }

    // Helpers

    private float RowLength(ShelfRow row)
    {
        return Vector3.Distance(row.start.position, row.end.position);
    }

    private float UsedLength(List<GameObject> row)
    {
        float total = 0f;
        foreach (GameObject prefab in row) total += GetWidth(prefab);
        return total + gap * Mathf.Max(0, row.Count - 1);
    }

    private float GetWidth(GameObject prefab)
    {
        MeshFilter meshFilter = prefab.GetComponentInChildren<MeshFilter>();
        return meshFilter.sharedMesh.bounds.size.x * prefab.transform.localScale.x;
    }
}