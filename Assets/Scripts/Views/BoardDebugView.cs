using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Core.Turn;
using Core.Board;
using Core.Rules;
using Core.Players;
using TMPro; // Standard Unity TextMeshPro or TextMesh

namespace Views
{
    public class BoardDebugView : MonoBehaviour
    {
        [Header("Settings")]
        public float hexSize = 1.0f;
        public int seed = 12345;
        public List<string> playerNames = new List<string> { "Alice", "Bob", "Charlie", "David" };

        private TurnManager _turnManager;
        private List<GameObject> _spawnedObjects = new List<GameObject>();
        private GameObject _robberGO;
        // Map coord string to GameObject for highlighting
        private Dictionary<string, GameObject> _tileGOs = new Dictionary<string, GameObject>();

        // Robber UI
        private bool _showRobberStealUI = false;
        private List<Player> _robberVictimCandidates = new List<Player>();
        private HexCoord _pendingRobberLoc;

        // Discard UI
        private Dictionary<ResourceType, int> _discardSelection = new Dictionary<ResourceType, int>();
        private int _discardTargetPlayerId = -1;

        void Start()
        {
            // Initialize Core Logic
            _turnManager = new TurnManager(seed, playerNames);
            
            RenderBoard();
        }

        [ContextMenu("Regenerate (Random)")]
        public void RegenerateRandom()
        {
            seed = UnityEngine.Random.Range(0, 10000);
            RegenerateInternal();
        }

        [ContextMenu("Regenerate (Current Seed)")]
        public void RegenerateCurrent()
        {
            RegenerateInternal();
        }

        private void RegenerateInternal()
        {
            // Clear old objects
            while (transform.childCount > 0)
            {
                DestroyImmediate(transform.GetChild(0).gameObject);
            }
            _spawnedObjects.Clear();
            _tileGOs.Clear();

            Debug.Log($"Regenerating Board with Seed: {seed}");
            _turnManager = new TurnManager(seed, playerNames);
            RenderBoard();
        }

        void Update()
        {
            UpdateHighlights();
            UpdateRobberVisual();

            if (UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
            {
                HandleClick();
            }
        }

        private void UpdateHighlights()
        {
            if (_turnManager == null) return;
            
            int roll = _turnManager.State.LastRoll;
            
            foreach(var tile in _turnManager.State.Board.Tiles.Values)
            {
                string key = tile.Coord.ToString();
                if (_tileGOs.ContainsKey(key))
                {
                    GameObject go = _tileGOs[key];
                    if (tile.NumberToken == roll && roll != 0)
                    {
                        go.transform.localScale = Vector3.Lerp(go.transform.localScale, Vector3.one * 1.1f, Time.deltaTime * 5f);
                    }
                    else
                    {
                        go.transform.localScale = Vector3.Lerp(go.transform.localScale, Vector3.one, Time.deltaTime * 5f);
                    }
                }
            }

        }

        private void UpdateRobberVisual()
        {
            if (_turnManager == null) return;
            
            HexCoord robberPos = _turnManager.State.RobberPosition;
            Vector3 worldPos = HexToWorld(robberPos, hexSize);
            
            if (_robberGO == null)
            {
                _robberGO = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _robberGO.name = "Robber";
                _robberGO.transform.SetParent(transform);
                _robberGO.transform.localScale = new Vector3(hexSize * 0.5f, hexSize * 0.5f, hexSize * 0.5f);
                _robberGO.GetComponent<Renderer>().material.color = Color.black;
                // Remove collider so it doesn't block clicks
                Destroy(_robberGO.GetComponent<Collider>());
            }
            
            // Lerp position
            _robberGO.transform.position = Vector3.Lerp(_robberGO.transform.position, worldPos + Vector3.up * 0.5f, Time.deltaTime * 5f);
        }

        private void RenderBoard()
        {
            BoardGraph board = _turnManager.State.Board;

            foreach (var tile in board.Tiles.Values)
            {
                Vector3 pos = HexToWorld(tile.Coord, hexSize);
                Color color = GetColorForType(tile.Type);
                
                CreateHexTile(pos, color, tile.NumberToken, tile.Coord.ToString());
            }
            
            RenderBuildings();
        }

        private Color GetColorForType(TileType type)
        {
            switch (type)
            {
                case TileType.Field: return Color.yellow;      // Wheat
                case TileType.Hills: return Color.red;         // Brick
                case TileType.Forest: return new Color(0, 0.5f, 0); // Dark Green
                case TileType.Pasture: return new Color(0.5f, 1f, 0.5f); // Light Green
                case TileType.Mountain: return Color.gray;     // Ore
                case TileType.Desert: return new Color(0.8f, 0.7f, 0.5f); // Beige
                default: return Color.white;
            }
        }

        private Vector3 HexToWorld(HexCoord c, float size)
        {
            // Axial to World
            // x = size * 3/2 * q
            // z = size * sqrt(3) * (r + q/2)
            float x = size * 1.5f * c.q;
            float z = size * Mathf.Sqrt(3f) * (c.r + c.q / 2f);
            return new Vector3(x, 0, z);
        }

        private void CreateHexTile(Vector3 position, Color color, int number, string coordDebug)
        {
            // 1. Create GameObject
            GameObject go = new GameObject($"Tile_{coordDebug}");
            go.transform.position = position;
            go.transform.SetParent(this.transform);
            _spawnedObjects.Add(go);
            _tileGOs[coordDebug] = go;

            // 2. Add Mesh
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            
            mf.mesh = GenerateHexMesh(hexSize);
            
            // Fix Material Leak: Use sharedMaterial and create the material explicitly
            var mat = new Material(Shader.Find("Unlit/Color"));
            mat.color = color;
            mr.sharedMaterial = mat;

            // 3. Add Number Text
            if (number != 0)
            {
                GameObject textObj = new GameObject("Number");
                textObj.transform.SetParent(go.transform);
                // Lift text up slightly more due to volume
                textObj.transform.localPosition = Vector3.up * 0.25f;
                
                TextMesh tm = textObj.AddComponent<TextMesh>();
                tm.text = number.ToString();
                tm.characterSize = 0.5f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.color = (number == 6 || number == 8) ? Color.red : Color.black;
                
                textObj.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
        }

        private Mesh GenerateHexMesh(float size)
        {
            float height = 0.2f;
            Mesh mesh = new Mesh();
            
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            
            // Generate Top Face (Up)
            // Center
            verts.Add(new Vector3(0, height/2, 0)); 
            for (int i = 0; i < 6; i++)
            {
                // Flat Topped: 0, 60, 120...
                float angle_rad = Mathf.Deg2Rad * (60 * i);
                verts.Add(new Vector3(size * Mathf.Cos(angle_rad), height/2, size * Mathf.Sin(angle_rad)));
            }
            // Top Triangles (Center 0, Next, Current) -> Clockwise for Up Normal
            for (int i = 0; i < 6; i++)
            {
                // Indices relative to this block start (0)
                int center = 0;
                int current = i + 1;
                int next = (i + 1) % 6 + 1;
                if (i == 5) next = 1;
                
                tris.Add(center);
                tris.Add(next);
                tris.Add(current);
            }

            // Generate Bottom Face (Down)
            int bottomOffset = verts.Count;
            verts.Add(new Vector3(0, -height/2, 0)); 
            for (int i = 0; i < 6; i++)
            {
                // Flat Topped
                float angle_rad = Mathf.Deg2Rad * (60 * i);
                verts.Add(new Vector3(size * Mathf.Cos(angle_rad), -height/2, size * Mathf.Sin(angle_rad)));
            }
            // Bottom Triangles (Center, Current, Next) -> Clockwise for Down Normal (because we look from bottom)
            for (int i = 0; i < 6; i++)
            {
                int center = bottomOffset + 0;
                int current = bottomOffset + i + 1;
                int next = bottomOffset + ((i + 1) % 6 + 1);
                if (i == 5) next = bottomOffset + 1;

                tris.Add(center);
                tris.Add(current);
                tris.Add(next);
            }
            
            // Sides
            for (int i = 0; i < 6; i++)
            {
                // Get coords for this segment (TopCurrent, TopNext, BottomNext, BottomCurrent)
                // Flat topped angles
                float angle1 = Mathf.Deg2Rad * (60 * i);
                float angle2 = Mathf.Deg2Rad * (60 * ((i + 1) % 6));
                
                Vector3 tp1 = new Vector3(size * Mathf.Cos(angle1), height/2, size * Mathf.Sin(angle1));
                Vector3 tp2 = new Vector3(size * Mathf.Cos(angle2), height/2, size * Mathf.Sin(angle2));
                Vector3 bp1 = new Vector3(size * Mathf.Cos(angle1), -height/2, size * Mathf.Sin(angle1));
                Vector3 bp2 = new Vector3(size * Mathf.Cos(angle2), -height/2, size * Mathf.Sin(angle2));

                int baseIdx = verts.Count;
                verts.Add(tp1); // 0
                verts.Add(tp2); // 1
                verts.Add(bp2); // 2
                verts.Add(bp1); // 3
                
                // Triangle 1: Top1 -> Top2 -> Bottom2
                tris.Add(baseIdx + 0);
                tris.Add(baseIdx + 1);
                tris.Add(baseIdx + 2);
                
                // Triangle 2: Top1 -> Bottom2 -> Bottom1
                tris.Add(baseIdx + 0);
                tris.Add(baseIdx + 2);
                tris.Add(baseIdx + 3);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            
            return mesh;
        }

        private void HandleClick()
        {
            Vector2 mousePos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
            Ray ray = Camera.main.ScreenPointToRay(mousePos);
            Plane plane = new Plane(Vector3.up, 0);
            if (plane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                ProcessBoardClick(hitPoint);
            }
        }

        private void ProcessBoardClick(Vector3 hitPoint)
        {
            // 1. Convert to Fractional Hex
            float q = (2f / 3f * hitPoint.x) / hexSize;
            float r = ((-1f / 3f * hitPoint.x) + (Mathf.Sqrt(3) / 3f * hitPoint.z)) / hexSize;
            
            // Round to nearest Hex
            HexCoord centerHex = RoundToHex(q, r);
            
            if (_turnManager == null) return;

            // Handle Robber Placement
            if (_turnManager.State.CurrentPhase == GamePhase.RobberPlacement)
            {
                // Must be a valid tile
                if (!_turnManager.State.Board.Tiles.ContainsKey(centerHex)) return;
                
                // Identify Victim (Simple Logic: First other player with building)
                var robberTile = _turnManager.State.Board.Tiles[centerHex];
                
                // Identify Valid Victims
                var distinctVictims = new HashSet<int>();
                foreach(var v in robberTile.Vertices)
                {
                    if (v.OwnerID != -1 && v.OwnerID != _turnManager.State.CurrentPlayerIndex)
                    {
                         var victim = _turnManager.State.Players.Find(p => p.Id == v.OwnerID);
                         if (victim != null && victim.ResourceCount() > 0) distinctVictims.Add(v.OwnerID);
                    }
                }
                
                if (distinctVictims.Count > 1)
                {
                    // Show Selection UI
                    _pendingRobberLoc = centerHex;
                    _robberVictimCandidates.Clear();
                    foreach(var id in distinctVictims) 
                        _robberVictimCandidates.Add(_turnManager.State.Players.Find(p => p.Id == id));
                    
                    _showRobberStealUI = true;
                    return;
                }
                
                // Else Single or None
                int victimId = distinctVictims.Count == 1 ? distinctVictims.First() : -1;
                
                var action = new MoveRobberAction(_turnManager.State.CurrentPlayerIndex, centerHex, victimId);
                if (_turnManager.PerformAction(action))
                {
                    Debug.Log("Robber Moved!");
                    // _robberGO will update in Update loop
                }
                return;
            }
            
            // Search candidates (center + neighbors) for best hit
            var candidates = new List<HexCoord> { centerHex };
            for(int i=0; i<6; i++) candidates.Add(centerHex.Neighbor(i));

            Vertex bestV = null;
            float minVDist = 0.3f * hexSize;

            foreach (var coord in candidates) {
                if (!_turnManager.State.Board.Tiles.ContainsKey(coord)) continue;
                var t = _turnManager.State.Board.Tiles[coord];
                foreach (var v in t.Vertices) {
                    Vector3 vPos = VertexToWorld(v.Key, hexSize);
                    float dist = Vector3.Distance(hitPoint, vPos);
                    if (dist < minVDist) { minVDist = dist; bestV = v; }
                }
            }

            if (bestV != null)
            {
                // Check if already owned by current player -> Upgrade to City
                if (bestV.OwnerID == _turnManager.State.CurrentPlayerIndex && bestV.Building == BuildingType.Settlement)
                {
                    var action = new BuildCityAction(_turnManager.State.CurrentPlayerIndex, bestV.Key);
                     if (_turnManager.PerformAction(action))
                    {
                        Debug.Log($"Upgraded to City at {bestV.Key}");
                        RenderBuildings();
                        return;
                    }
                }
                // Else try Build Settlement
                else if (bestV.OwnerID == -1)
                {
                    var action = new BuildSettlementAction(_turnManager.State.CurrentPlayerIndex, bestV.Key);
                    if (_turnManager.PerformAction(action))
                    {
                        Debug.Log($"Built Settlement at {bestV.Key}");
                        RenderBuildings();
                        return;
                    }
                }
            }
            
            // Check Edges
            Edge bestE = null;
            float minEDist = 0.3f * hexSize; // Threshold

            foreach (var coord in candidates) {
                if (!_turnManager.State.Board.Tiles.ContainsKey(coord)) continue;
                var t = _turnManager.State.Board.Tiles[coord];
                foreach(var e in t.Edges) {
                    Vector3 ePos = EdgeToWorld(e.Key, hexSize);
                    float dist = Vector3.Distance(hitPoint, ePos);
                    if (dist < minEDist) { minEDist = dist; bestE = e; }
                }
            }

            if (bestE != null)
            {
                // Try Build Road
                var action = new BuildRoadAction(_turnManager.State.CurrentPlayerIndex, bestE.Key);
                if (_turnManager.PerformAction(action))
                {
                    Debug.Log($"Built Road at {bestE.Key}");
                    RenderBuildings();
                }
            }
        }
        
        // Debug Input
        void OnGUI()
        {
            if (_turnManager == null) return;
            // GUI Status
            string status = $"Phase: {_turnManager.State.CurrentPhase}\n";
            status += $"Player: {_turnManager.State.CurrentPlayer.Name}\n";
            if (_turnManager.State.LastRoll > 0)
            {
                status += $"Last Roll: {_turnManager.State.LastRoll}\n";
            }
            
            // Victory Stats
            status += $"Longest Road: {GetPlayerName(_turnManager.State.LongestRoadOwnerId)}\n";
            status += $"Largest Army: {GetPlayerName(_turnManager.State.LargestArmyOwnerId)}\n";

            // Show Resources
            status += "Resources:\n";
            foreach(var kvp in _turnManager.State.CurrentPlayer.Resources)
            {
                if (kvp.Value > 0) status += $"{kvp.Key}: {kvp.Value}  ";
            }
            status += "\n";

            if (_turnManager.State.CurrentPhase == Core.Rules.GamePhase.InitialPlacement)
            {
                string step = _turnManager.State.InitialPlacementStep == 0 ? "Place Settlement" : "Place Road";
                status += $"Action: {step}";
            }
            else if (_turnManager.State.CurrentPhase == Core.Rules.GamePhase.RobberPlacement)
            {
                status += "Action: Move Robber (Click a Tile)";
            }
            else if (_turnManager.State.CurrentPhase == Core.Rules.GamePhase.RoadBuilding)
            {
                status += $"Action: Place Road ({_turnManager.State.RoadBuildingRoadsPlaced}/2)";
            }
            
            GUILayout.Label(status);

            // VP Scores
            GUILayout.Space(10);
            GUILayout.Label("<b>Scores:</b>");
            foreach(var p in _turnManager.State.Players)
            {
                int vp = _turnManager.CalculateVictoryPoints(p);
                GUILayout.Label($"{p.Name}: {vp} VP (Knights: {p.KnightsPlayed})");
            }

            // Game Over Screen
            if (_turnManager.State.CurrentPhase == Core.Rules.GamePhase.GameOver)
            {
                var winner = _turnManager.State.Players.OrderByDescending(p => _turnManager.CalculateVictoryPoints(p)).First();
                // GUI.Box(new Rect(0, 0, Screen.width, Screen.height), ""); 
                
                GUILayout.BeginArea(new Rect((Screen.width-300)/2, (Screen.height-200)/2, 300, 200));
                GUI.Box(new Rect(0,0,300,200), "GAME OVER");
                GUILayout.Space(50);
                GUILayout.Label($"Winner: {winner.Name}!", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20 });
                GUILayout.Label($"Score: {_turnManager.CalculateVictoryPoints(winner)} VP", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter });
                if (GUILayout.Button("Close"))
                {
                     // Do nothing
                }
                GUILayout.EndArea();
                return; 
            }
            
            if (_turnManager.State.CurrentPhase == Core.Rules.GamePhase.DiceRoll)
            {
                if (GUILayout.Button("Roll Dice"))
                {
                    _turnManager.RollDice();
                }
            }
            else if (GUILayout.Button("End Turn"))
            {
                _turnManager.EndTurn();
                Debug.Log("Turn Ended");
            }
            
            // Trade Button
            if (_turnManager.State.CurrentPhase == Core.Rules.GamePhase.Action)
            {
                GUILayout.Space(10);
                if (GUILayout.Button("Trade..."))
                {
                    _showTradeUI = !_showTradeUI;
                    if (_showTradeUI) InitTradeState();
                }

                if (GUILayout.Button("Buy Dev Card (Ore, Wheat, Sheep)"))
                {
                    var action = new BuyDevCardAction(_turnManager.State.CurrentPlayerIndex);
                    if (_turnManager.PerformAction(action))
                    {
                        Debug.Log("Bought Card!");
                    }
                    else
                    {
                        Debug.LogWarning("Failed to buy card (Cost: 1 Ore, 1 Wheat, 1 Sheep)");
                    }
                }
            }

            GUILayout.Space(10);
            GUILayout.Label("Dev Cards:");
            if (_turnManager.State.CurrentPlayer.HandDevCards.Count == 0)
            {
                GUILayout.Label("(None)");
            }
            else
            {
                // ToList to allow modification
                var hand = new List<DevCardType>(_turnManager.State.CurrentPlayer.HandDevCards);
                foreach(var c in hand)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"- {c}");
                    if (_turnManager.State.CurrentPhase == Core.Rules.GamePhase.Action)
                    {
                        if (GUILayout.Button("Play", GUILayout.Width(50)))
                        {
                            if (c == DevCardType.Knight)
                            {
                                var action = new PlayKnightAction(_turnManager.State.CurrentPlayerIndex);
                                _turnManager.PerformAction(action);
                            }
                            else if (c == DevCardType.YearOfPlenty)
                            {
                                _showYoPUI = true;
                            }
                            else if (c == DevCardType.Monopoly)
                            {
                                _showMonoUI = true;
                            }
                            else if (c == DevCardType.RoadBuilding)
                            {
                                var action = new PlayRoadBuildingAction(_turnManager.State.CurrentPlayerIndex);
                                _turnManager.PerformAction(action);
                            }
                            else
                            {
                                Debug.Log($"{c} provides passive benefit or requires complex UI.");
                            }
                        }
                    }
                    GUILayout.EndHorizontal();
                }
            }

            if (_showTradeUI) DrawTradeUI();
            if (_showYoPUI) DrawYoPUI();
            if (_showMonoUI) DrawMonoUI();
            if (_showRobberStealUI) DrawRobberStealUI();
            
            // Check Discard Phase
            if (_turnManager.State.CurrentPhase == GamePhase.Discarding)
            {
                 DrawDiscardUI();
            }

            DrawPortLabels();
        }

        private void DrawDiscardUI()
        {
            if (_turnManager.State.PendingDiscards.Count == 0) return;
            
            // Pick first player pending
            int pid = _turnManager.State.PendingDiscards.First();
            if (_discardTargetPlayerId != pid)
            {
                // Reset Selection
                _discardTargetPlayerId = pid;
                _discardSelection.Clear();
                _discardSelection[ResourceType.Wood] = 0;
                _discardSelection[ResourceType.Brick] = 0;
                _discardSelection[ResourceType.Sheep] = 0;
                _discardSelection[ResourceType.Wheat] = 0;
                _discardSelection[ResourceType.Ore] = 0;
            }
            
            var player = _turnManager.State.Players.Find(p => p.Id == pid);
            if (player == null) return;

            int totalHolding = player.ResourceCount();
            int neededToDiscard = totalHolding / 2;
            int currentSelected = _discardSelection.Values.Sum();
            
            float w = 350;
            float h = 400;
            float x = (Screen.width - w) / 2;
            float y = (Screen.height - h) / 2;
            
            GUI.Box(new Rect(x, y, w, h), $"Discarding: {player.Name}");
            GUILayout.BeginArea(new Rect(x+10, y+30, w-20, h-40));
            
            GUILayout.Label($"Must discard {neededToDiscard} cards (Holding {totalHolding})");
            GUILayout.Label($"Selected: {currentSelected}");
            
            foreach(var type in _discardSelection.Keys.ToList())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{type}: {_discardSelection[type]} (Have: {player.GetResourceCount(type)})", GUILayout.Width(150));
                
                if (GUILayout.Button("-", GUILayout.Width(30)))
                {
                    if (_discardSelection[type] > 0) _discardSelection[type]--;
                }
                
                if (GUILayout.Button("+", GUILayout.Width(30)))
                {
                    // Can only select if we have it
                    if (_discardSelection[type] < player.GetResourceCount(type))
                        _discardSelection[type]++;
                }
                GUILayout.EndHorizontal();
            }
            
            GUILayout.FlexibleSpace();
            
            if (currentSelected == neededToDiscard)
            {
                if (GUILayout.Button("Confirm Discard", GUILayout.Height(40)))
                {
                    var action = new DiscardResourcesAction(pid, new Dictionary<ResourceType, int>(_discardSelection));
                    if (_turnManager.PerformAction(action))
                    {
                        // Reset for next
                        _discardTargetPlayerId = -1;
                    }
                }
            }
            else
            {
                GUILayout.Label($"Select exactly {neededToDiscard} cards.");
            }
            
            GUILayout.EndArea();
        }

        private void DrawRobberStealUI()
        {
            float w = 300;
            float h = 100 + _robberVictimCandidates.Count * 40;
            float x = (Screen.width - w) / 2;
            float y = (Screen.height - h) / 2;
            
            GUI.Box(new Rect(x, y, w, h), "Choose One to Steal From");
            
            float cy = y + 30;
            foreach(var p in _robberVictimCandidates)
            {
                if (GUI.Button(new Rect(x + 10, cy, w - 20, 30), $"{p.Name} ({p.ResourceCount()} cards)"))
                {
                    // Execute
                    var action = new MoveRobberAction(_turnManager.State.CurrentPlayerIndex, _pendingRobberLoc, p.Id);
                    if (_turnManager.PerformAction(action))
                    {
                        Debug.Log($"Robber Moved, Stole from {p.Name}!");
                        RenderBuildings();
                    }
                    _showRobberStealUI = false;
                    _robberVictimCandidates.Clear();
                }
                cy += 40;
            }
            
            if (GUI.Button(new Rect(x + 10, cy, w - 20, 30), "Cancel"))
            {
                _showRobberStealUI = false;
            }
        }

        private void DrawPortLabels()
        {
             if (_turnManager?.State?.Board == null) return;

             foreach (var vertex in _turnManager.State.Board.Vertices.Values)
             {
                 if (vertex.Port != Core.Rules.PortType.None)
                 {
                     Vector3 pos = VertexToWorld(vertex.Key, hexSize);
                     
                     // Offset outwards for better visibility/clicking
                     Vector3 dir = pos; 
                     pos += dir.normalized * (hexSize * 0.4f);

                     var screenPos = Camera.main.WorldToScreenPoint(pos);
                     screenPos.y = Screen.height - screenPos.y;
                     
                     if (screenPos.z > 0) 
                     {
                         string pName = vertex.Port.ToString().Replace("Generic", "").Replace("2to1", " 2:1").Replace("3to1", " 3:1");
                         
                         var style = new GUIStyle(GUI.skin.label);
                         style.alignment = TextAnchor.MiddleCenter;
                         style.normal.textColor = Color.cyan;
                         style.fontStyle = FontStyle.Bold;
                         
                         // Centered Rect
                         GUI.Label(new Rect(screenPos.x - 50, screenPos.y - 10, 100, 20), pName, style);
                     }
                 }
             }
        }

        private void RenderBuildings()
        {
            // Clear old buildings (Hack: Delete "Building_*" objects)
            var existing = new List<GameObject>();
            foreach(Transform child in transform) {
                if (child.name.StartsWith("Building_") || child.name.StartsWith("Road_") || child.name.StartsWith("DebugSphere_")) 
                    existing.Add(child.gameObject);
            }
            foreach(var e in existing) DestroyImmediate(e);
            
            // Render Settlements
            foreach(var v in _turnManager.State.Board.Vertices.Values)
            {
                if (v.OwnerID != -1)
                {
                    Vector3 pos = VertexToWorld(v.Key, hexSize);
                    Color pColor = GetPlayerColor(v.OwnerID);
                    
                    if (v.Building == BuildingType.City)
                    {
                        CreateCityVisual(pos, pColor, v.Key.ToString());
                    }
                    else
                    {
                        CreateSettlementVisual(pos, pColor, v.Key.ToString());
                    }
                }
            }

            // Render Roads
            foreach(var e in _turnManager.State.Board.Edges.Values)
            {
                if (e.OwnerID != -1)
                {
                    Vector3 pos = EdgeToWorld(e.Key, hexSize);
                    
                    if (e.Vertices.Count >= 2)
                    {
                        Vector3 p1 = VertexToWorld(e.Vertices[0].Key, hexSize);
                        Vector3 p2 = VertexToWorld(e.Vertices[1].Key, hexSize);
                        
                        Color pColor = GetPlayerColor(e.OwnerID);
                        CreateRoadVisual(p1, p2, pColor, e.Key.ToString());
                    }
                }
            }
        }

        private void CreateSettlementVisual(Vector3 pos, Color color, string id)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = $"Building_Settlement_{id}";
            go.transform.SetParent(transform);
            go.transform.position = pos + Vector3.up * 0.2f;
            go.transform.localScale = Vector3.one * (hexSize * 0.3f);
            go.GetComponent<Renderer>().material.color = color;
        }

        private void CreateCityVisual(Vector3 pos, Color color, string id)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"Building_City_{id}";
            go.transform.SetParent(transform);
            go.transform.position = pos + Vector3.up * 0.25f;
            go.transform.localScale = Vector3.one * (hexSize * 0.4f);
            go.GetComponent<Renderer>().material.color = color;
        }

        private void CreateRoadVisual(Vector3 start, Vector3 end, Color color, string id)
        {
            Vector3 mid = (start + end) / 2f;
            Vector3 dir = end - start;
            
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"Building_Road_{id}";
            go.transform.SetParent(transform);
            go.transform.position = mid + Vector3.up * 0.15f;
            go.transform.rotation = Quaternion.LookRotation(dir);
            go.transform.localScale = new Vector3(hexSize * 0.1f, hexSize * 0.1f, dir.magnitude);
            go.GetComponent<Renderer>().material.color = color;
        }

        private Color GetPlayerColor(int playerId)
        {
            if (playerId == 0) return Color.blue;
            if (playerId == 1) return new Color(1f, 0.5f, 0f); // Orange
            if (playerId == 2) return Color.white;
            if (playerId == 3) return Color.red;
            return Color.black; // Fallback
        }

        // --- Math Helpers ---

        private HexCoord RoundToHex(float q, float r)
        {
            float s = -q - r;
            int qi = Mathf.RoundToInt(q);
            int ri = Mathf.RoundToInt(r);
            int si = Mathf.RoundToInt(s);
            
            float q_diff = Mathf.Abs(qi - q);
            float r_diff = Mathf.Abs(ri - r);
            float s_diff = Mathf.Abs(si - s);

            if (q_diff > r_diff && q_diff > s_diff)
                qi = -ri - si;
            else if (r_diff > s_diff)
                ri = -qi - si;
            // else si...
            
            return new HexCoord(qi, ri);
        }

        private Vector3 VertexToWorld(VertexKey key, float size)
        {
             // Vertex is at the average of its 3 tiles
             Vector3 p1 = HexToWorld(key.A, size);
             Vector3 p2 = HexToWorld(key.B, size);
             Vector3 p3 = HexToWorld(key.C, size);
             return (p1 + p2 + p3) / 3f;
        }
        
        private Vector3 EdgeToWorld(EdgeKey key, float size)
        {
            // Edge is at average of its 2 tiles
            Vector3 p1 = HexToWorld(key.A, size);
            Vector3 p2 = HexToWorld(key.B, size);
            return (p1 + p2) / 2f;
        }

        // --- Trading UI State ---
        private bool _showTradeUI = false;
        private int _tradeTab = 0; // 0 = Bank, 1 = Player
        private ResourceType _bankGive = ResourceType.Wood;
        private ResourceType _bankGet = ResourceType.Brick;
        
        // Player Trade State
        private int _tradeTargetIdx = 0;
        private Dictionary<ResourceType, int> _tradeOffer = new Dictionary<ResourceType, int>();
        private Dictionary<ResourceType, int> _tradeRequest = new Dictionary<ResourceType, int>();

        private void InitTradeState()
        {
            _tradeOffer.Clear();
            _tradeRequest.Clear();
            foreach(ResourceType r in System.Enum.GetValues(typeof(ResourceType)))
            {
                if (r == ResourceType.None) continue;
                _tradeOffer[r] = 0;
                _tradeRequest[r] = 0;
            }
        }

        private void DrawTradeUI()
        {
            float width = 300;
            float height = 400;
            Rect rect = new Rect((Screen.width - width)/2, (Screen.height - height)/2, width, height);
            GUI.Box(rect, "Trading Station");
            
            GUILayout.BeginArea(rect);
            GUILayout.Space(25);
            
            // Tabs
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Bank (4:1)", _tradeTab == 0 ? GUI.skin.button : GUI.skin.box)) _tradeTab = 0;
            if (GUILayout.Button("Player", _tradeTab == 1 ? GUI.skin.button : GUI.skin.box)) _tradeTab = 1;
            GUILayout.EndHorizontal();

            if (_tradeTab == 0) DrawBankTrade();
            else DrawPlayerTrade();

            if (GUILayout.Button("Close")) _showTradeUI = false;
            
            GUILayout.EndArea();
        }

         private void DrawBankTrade()
        {
            GUILayout.Space(10);
            GUILayout.Label("Give 4:");
            if (GUILayout.Button(_bankGive.ToString())) 
                _bankGive = NextResource(_bankGive);

            GUILayout.Label("Get 1:");
            if (GUILayout.Button(_bankGet.ToString())) 
                _bankGet = NextResource(_bankGet);

            GUILayout.Space(20);
            if (GUILayout.Button("Execute Trade"))
            {
                var action = new TradeBankAction(_turnManager.State.CurrentPlayerIndex, _bankGive, _bankGet);
                if (_turnManager.PerformAction(action))
                {
                    Debug.Log("Bank Trade Successful");
                    _showTradeUI = false;
                }
                else
                {
                    Debug.LogWarning("Trade Failed: Check resources");
                }
            }
        }

        private void DrawPlayerTrade()
        {
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Target:");
            // Simple Cycler for Target Player
            string targetName = _turnManager.State.Players[_tradeTargetIdx].Name;
            if (GUILayout.Button(targetName))
            {
                 _tradeTargetIdx = (_tradeTargetIdx + 1) % _turnManager.State.Players.Count;
                 if (_tradeTargetIdx == _turnManager.State.CurrentPlayerIndex) 
                    _tradeTargetIdx = (_tradeTargetIdx + 1) % _turnManager.State.Players.Count;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            
            // Left Col: My Offer
            GUILayout.BeginVertical("box");
            GUILayout.Label("My Offer");
            foreach(var r in new List<ResourceType>(_tradeOffer.Keys))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(r.ToString().Substring(0,2), GUILayout.Width(25));
                if(GUILayout.Button("-")) _tradeOffer[r] = Mathf.Max(0, _tradeOffer[r]-1);
                GUILayout.Label(_tradeOffer[r].ToString(), GUILayout.Width(20));
                if(GUILayout.Button("+")) _tradeOffer[r]++;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            // Right Col: Request
            GUILayout.BeginVertical("box");
            GUILayout.Label("Request");
            foreach(var r in new List<ResourceType>(_tradeRequest.Keys))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(r.ToString().Substring(0,2), GUILayout.Width(25));
                if(GUILayout.Button("-")) _tradeRequest[r] = Mathf.Max(0, _tradeRequest[r]-1);
                GUILayout.Label(_tradeRequest[r].ToString(), GUILayout.Width(20));
                if(GUILayout.Button("+")) _tradeRequest[r]++;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            if (GUILayout.Button("Propose & Execute"))
            {
                var action = new TradePlayerAction(_turnManager.State.CurrentPlayerIndex, _tradeTargetIdx, new Dictionary<ResourceType, int>(_tradeOffer), new Dictionary<ResourceType, int>(_tradeRequest));
                if (_turnManager.PerformAction(action))
                {
                    Debug.Log("Player Trade Successful");
                    _showTradeUI = false;
                }
                else
                {
                     Debug.LogWarning("Trade Failed: Check resources on both sides");
                }
            }
        }

        // --- Dev Card UI State ---
        private bool _showYoPUI = false;
        private bool _showMonoUI = false;
        private ResourceType _yop1 = ResourceType.Wood;
        private ResourceType _yop2 = ResourceType.Brick;
        private ResourceType _monoTarget = ResourceType.Ore;

        private void DrawYoPUI()
        {
            float width = 250;
            float height = 200;
            Rect rect = new Rect((Screen.width - width)/2, (Screen.height - height)/2, width, height);
            GUI.Box(rect, "Year of Plenty");
            
            GUILayout.BeginArea(rect);
            GUILayout.Space(30);
            
            GUILayout.Label("Select 2 Resources:");
            
            GUILayout.BeginHorizontal();
            if(GUILayout.Button(_yop1.ToString())) _yop1 = NextResource(_yop1);
            if(GUILayout.Button(_yop2.ToString())) _yop2 = NextResource(_yop2);
            GUILayout.EndHorizontal();

            GUILayout.Space(20);
            if(GUILayout.Button("Confirm"))
            {
                var action = new PlayYearOfPlentyAction(_turnManager.State.CurrentPlayerIndex, _yop1, _yop2);
                if(_turnManager.PerformAction(action))
                {
                    _showYoPUI = false;
                }
            }
            if(GUILayout.Button("Cancel")) _showYoPUI = false;
            
            GUILayout.EndArea();
        }

        private void DrawMonoUI()
        {
            float width = 250;
            float height = 200;
            Rect rect = new Rect((Screen.width - width)/2, (Screen.height - height)/2 + 210, width, height); // Offset
            GUI.Box(rect, "Monopoly");
            
            GUILayout.BeginArea(rect);
            GUILayout.Space(30);
            
            GUILayout.Label("Steal all of:");
            if(GUILayout.Button(_monoTarget.ToString())) _monoTarget = NextResource(_monoTarget);

            GUILayout.Space(20);
            if(GUILayout.Button("Confirm"))
            {
                var action = new PlayMonopolyAction(_turnManager.State.CurrentPlayerIndex, _monoTarget);
                if(_turnManager.PerformAction(action))
                {
                    _showMonoUI = false;
                }
            }
            if(GUILayout.Button("Cancel")) _showMonoUI = false;
            
            GUILayout.EndArea();
        }

        private ResourceType NextResource(ResourceType current)
        {
            var arr = System.Enum.GetValues(typeof(ResourceType));
            int idx = System.Array.IndexOf(arr, current);
            idx++;
            if (idx >= arr.Length) idx = 0;
            var next = (ResourceType)arr.GetValue(idx);
            if (next == ResourceType.None) return NextResource(next);
            return next;
        }
        private string GetPlayerName(int id)
        {
            if (id == -1) return "None";
            var p = _turnManager.State.Players.FirstOrDefault(x => x.Id == id);
            return p != null ? p.Name : "Unknown";
        }
    }
}
