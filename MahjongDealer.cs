using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem; 

public class MahjongDealer : MonoBehaviour
{
    [Header("Order: Bamboos 1-9, Dots 1-9, Characters 1-9, then Dragons")]
    public Sprite[] allPossibleFaces; 
    
    private Queue<Sprite> wall = new Queue<Sprite>();

    public List<Sprite> southHandSprites = new List<Sprite>();
    public List<Sprite> eastHandSprites = new List<Sprite>();
    public List<Sprite> northHandSprites = new List<Sprite>();
    public List<Sprite> westHandSprites = new List<Sprite>();

    [Header("Interaction Settings")]
    public float selectOffset = 0.2f; // How much the tile moves up when selected
    private GameObject selectedTile;
    private Vector3 originalPosition;

    [Header("Drawing Logic")]
    public TileSpawner spawner;      
    public GameObject tilePrefab;    
    private GameObject spawnedDrawTile; 
    private Sprite currentlyDrawnTile;

    [Header("Discard Pile Settings")]
    public Transform discardStartPoint;
    public float discardSpacingX = 1.5f; 
    public float discardSpacingZ = 2.0f;
    public int tilesPerRow = 6;

    private int tilesDiscardedTotal = 0;
    private bool hasDiscardedThisTurn = false;

    public enum TurnState { South, East, North, West }
    public TurnState currentTurn = TurnState.South;

    void Start() {
        Invoke("SetupAndDeal", 0.2f);
    }

    void Update(){

        // Left Click or Tap to Select/Discard
        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame){
        HandleTileInput();
        }
    }

    void SetupAndDeal(){
        List<Sprite> deckList = new List<Sprite>();
        foreach (Sprite s in allPossibleFaces){
            for (int j = 0; j < 4; j++) deckList.Add(s);
        }

        for (int i = 0; i < deckList.Count; i++){
            Sprite temp = deckList[i];
            int randomIndex = Random.Range(i, deckList.Count);
            deckList[i] = deckList[randomIndex];
            deckList[randomIndex] = temp;
        }
        
        wall = new Queue<Sprite>(deckList);

        for (int round = 0; round < 3; round++){
            DealToData(southHandSprites, 4);
            DealToData(eastHandSprites, 4);
            DealToData(northHandSprites, 4);
            DealToData(westHandSprites, 4);
        }

        DealToData(southHandSprites, 1);
        DealToData(eastHandSprites, 1);
        DealToData(northHandSprites, 1);
        DealToData(westHandSprites, 1);

        SortHand(southHandSprites);
        SortHand(eastHandSprites);
        SortHand(northHandSprites);
        SortHand(westHandSprites);

        ApplySouthVisuals();

        DrawTileSouth();
    }

    void DealToData(List<Sprite> handData, int count){
        for (int i = 0; i < count; i++){
            if (wall.Count > 0) handData.Add(wall.Dequeue());
        }
    }
    
    public void DrawTileSouth(){
        Debug.Log("DrawTileSouth Called"); 

        if (spawner == null) {
            Debug.LogError("SPAWNER IS MISSING! Drag TileSpawner into the Dealer Inspector slot.");
            return;
        }

        if (wall.Count > 0){
            currentlyDrawnTile = wall.Dequeue();
            southHandSprites.Add(currentlyDrawnTile);

            Vector3 drawPos = spawner.GetDrawSlotPosition(spawner.southPlayer);
            Quaternion rotation = Quaternion.Euler(spawner.southPlayer.rotationAngles);

            Debug.Log("Spawning 14th tile at: " + drawPos);

            if (spawnedDrawTile == null){
                spawnedDrawTile = Instantiate(tilePrefab, drawPos, rotation);
                spawnedDrawTile.name = "South_Draw_Slot";
                spawnedDrawTile.transform.localScale = spawner.southPlayer.baseScale;
            }
            else{
                spawnedDrawTile.transform.position = drawPos;
                spawnedDrawTile.SetActive(true);
            }
        UpdateTileVisual(spawnedDrawTile, currentlyDrawnTile);
        }
        else {
            Debug.LogWarning("Wall is empty!");
        }
        hasDiscardedThisTurn = false; // Player can now discard again
    }   

    void UpdateTileVisual(GameObject tileObj, Sprite sprite){
        Transform face = tileObj.transform.Find("Face");
        if (face != null){
            SpriteRenderer sr = face.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            face.localScale = new Vector3(0.0087f, 0.0087f, 0.0087f);
        }
    }

    void SortHand(List<Sprite> hand){
        hand.Sort((a, b) => {
            int suitA = int.Parse(a.name.Split('_')[0]);
            int suitB = int.Parse(b.name.Split('_')[0]);
            if (suitA != suitB) return suitA.CompareTo(suitB);
            
            string valA = a.name.Split('_')[1];
            string valB = b.name.Split('_')[1];
            if (int.TryParse(valA, out int nA) && int.TryParse(valB, out int nB))
                return nA.CompareTo(nB);
            return string.Compare(valA, valB);
        });
        ApplySouthVisuals(); 
    }

    void ApplySouthVisuals(){
        GameObject[] allObjects = GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        List<GameObject> physicalTiles = new List<GameObject>();
    
        foreach (GameObject obj in allObjects){
            if (obj.name.StartsWith("South_Tile_")) {
                physicalTiles.Add(obj);
            }
        }

        physicalTiles.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        for (int i = 0; i < physicalTiles.Count; i++){
            if (i < southHandSprites.Count){
                physicalTiles[i].SetActive(true);
                UpdateTileVisual(physicalTiles[i], southHandSprites[i]);
                Vector3 pos = physicalTiles[i].transform.position;
                physicalTiles[i].transform.position = new Vector3(pos.x, -0.5f, pos.z);
            }
            else{
                physicalTiles[i].SetActive(false);
            }
        }
    }
    
    void HandleTileInput(){
    
        Vector2 mousePos = Pointer.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        if (currentTurn != TurnState.South) return;
    

        if (Physics.Raycast(ray, out RaycastHit hit, 100f)){
            // This looks up the hierarchy to find the name in any parent
            GameObject hitObj = hit.collider.gameObject;
            GameObject tileRoot = null;

            if (hitObj.name.Contains("South_Tile") || hitObj.name.Contains("South_Draw_Slot")){
                tileRoot = hitObj;
            }
            else if (hit.transform.parent != null && hit.transform.parent.name.Contains("South_Tile")){
                tileRoot = hit.transform.parent.gameObject;
            }

            if (tileRoot != null){
                Debug.Log("Success! Selected: " + tileRoot.name);
                if (selectedTile == tileRoot){
                    DiscardTile(tileRoot);
                }
                else{
                    DeselectCurrentTile(); 
                    SelectTile(tileRoot);
                }
            }
            else{
                Debug.Log("Hit something else: " + hitObj.name);
            }
        }
    }

    void SelectTile(GameObject tile){
        selectedTile = tile;
        originalPosition = tile.transform.position;
    
        tile.transform.position += Vector3.up * selectOffset;
    }

    void DeselectCurrentTile(){
        if (selectedTile != null){
            selectedTile.transform.position = originalPosition;
            selectedTile = null;
        }
    }

    void DiscardTile(GameObject tile){
        // Prevent multiple discards
        if (hasDiscardedThisTurn) {
            Debug.Log("Already discarded this turn!");
            return; 
        }

        Sprite discardedSprite;
        if (tile == spawnedDrawTile) {
            discardedSprite = currentlyDrawnTile;
        } else {
            discardedSprite = tile.transform.Find("Face").GetComponent<SpriteRenderer>().sprite;
        }

        GameObject discardProp = Instantiate(tilePrefab, tile.transform.position, tile.transform.rotation);
        discardProp.name = "Discarded_History_" + tilesDiscardedTotal;
        UpdateTileVisual(discardProp, discardedSprite);

        int row = tilesDiscardedTotal / tilesPerRow;
        int col = tilesDiscardedTotal % tilesPerRow;
        Vector3 discardPos = discardStartPoint.position + (discardStartPoint.right * col * discardSpacingX) - 
                         (discardStartPoint.forward * row * discardSpacingZ);

        discardProp.transform.position = discardPos;
        discardProp.transform.rotation = Quaternion.Euler(118.78f, -11.095f, 3.615f);
        discardProp.transform.localScale = tile.transform.localScale * 0.6f;
    
        if(discardProp.TryGetComponent<BoxCollider>(out var colld)) colld.enabled = false;

        southHandSprites.Remove(discardedSprite);
        if (spawnedDrawTile != null) spawnedDrawTile.SetActive(false);

        SortHand(southHandSprites);
        ApplySouthVisuals(); // This pushes new sprites into the 13 static slots

        tilesDiscardedTotal++;
        selectedTile = null;
    
        hasDiscardedThisTurn = true; 
        Debug.Log("South Turn Ended. Triggering East Turn.");

        Invoke("DrawTileEast", 1.0f);
    }

    public void DrawTileEast(){
        if (wall.Count > 0){
            Sprite drawnSprite = wall.Dequeue();
            eastHandSprites.Add(drawnSprite);

            Vector3 drawPos = spawner.GetDrawSlotPosition(spawner.eastOpponent);
            Quaternion rotation = Quaternion.Euler(spawner.eastOpponent.rotationAngles);

            GameObject eastTile = Instantiate(tilePrefab, drawPos, rotation);
            eastTile.name = "East_Drawn_Tile";
            eastTile.transform.localScale = spawner.eastOpponent.baseScale;

            UpdateTileVisual(eastTile, drawnSprite); 
        
            Debug.Log("East has drawn a tile.");

            // If East is an AI, you would call their discard logic here after a delay
            currentTurn = TurnState.East; // Move to East
        }
    }
}
