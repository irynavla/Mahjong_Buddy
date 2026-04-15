using UnityEngine;

public class TileSpawner : MonoBehaviour
{
    [System.Serializable]
    public class SideSettings
    {
        public string sideName;
        public Vector3 rowStart;
        public Vector3 rowEnd;
        public Vector3 rotationAngles;
        public Vector3 baseScale = Vector3.one;
        
    }
[Header("Draw Settings")]
public float drawGap = 0.1f; //

    [Header("Tile Settings")]
    public GameObject tilePrefab;
    public int numberOfTiles = 13;

    [Header("Per-Side Layouts")]
    public SideSettings southPlayer;
    public SideSettings northOpponent;
    public SideSettings eastOpponent;
    public SideSettings westOpponent;

    [Header("East/West Slant Settings")]
    public float slantAmount = 0.25f; 
    public float depthAmount = 0.1f; 

    void Start()
    {
        SpawnSide(southPlayer);
        SpawnSide(northOpponent);
        SpawnSide(eastOpponent);
        SpawnSide(westOpponent);
    }

    void SpawnSide(SideSettings settings)
    {
        if (tilePrefab == null) return;
        Quaternion rotation = Quaternion.Euler(settings.rotationAngles);

        for (int i = 0; i < numberOfTiles; i++)
        {
            Vector3 spawnPosition = CalculatePosition(settings, i);
            GameObject tile = Instantiate(tilePrefab, spawnPosition, rotation);
            tile.name = settings.sideName + "_Tile_" + i;
            tile.transform.parent = this.transform;
            tile.transform.localScale = settings.baseScale;
        }
    }

    // Inside TileSpawner.cs
public Vector3 CalculatePosition(SideSettings settings, int index)
{
    // CHANGE: Use numberOfTiles instead of numberOfTiles - 1
    // This makes the 13th tile (index 12) stop BEFORE the end,
    // leaving index 13 exactly at the rowEnd point.
    float t = (float)index / (numberOfTiles); 
    
    Vector3 pos = Vector3.Lerp(settings.rowStart, settings.rowEnd, t);

    if (settings.sideName == "West")
        pos += new Vector3(slantAmount * index, 0, -depthAmount * index);
    else if (settings.sideName == "East")
        pos += new Vector3(-slantAmount * index, 0, -depthAmount * index);

    return pos;
}

 public Vector3 GetDrawSlotPosition(SideSettings settings)
{
    // 1. Calculate the position for the 14th tile (index 13)
    // We divide by 12 (numberOfTiles - 1) to keep the spacing consistent with the hand
    float t = 13f / (numberOfTiles - 1); 
    Vector3 basePos = Vector3.Lerp(settings.rowStart, settings.rowEnd, t);

    // Apply slanting for East/West if necessary
    if (settings.sideName == "West")
        basePos += new Vector3(slantAmount * 13, 0, -depthAmount * 13);
    else if (settings.sideName == "East")
        basePos += new Vector3(-slantAmount * 13, 0, -depthAmount * 13);

    // 2. Find the direction the row is traveling
    Vector3 direction = (settings.rowEnd - settings.rowStart).normalized;

    // 3. Add the constant 0.1 gap
    return basePos + (direction * 0.1f);
}
}