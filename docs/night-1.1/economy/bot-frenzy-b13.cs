// Scripted boosted game that also uses the Frenzy Room. Paste into Unity MCP execute_code (codedom) in Play mode on a fresh save with Double Scrap.
// Before pasting: SessionState "botFactor" (float, the frenzy.dropFactor to play with) and "botLog" (log file name in the scratchpad folder).
bool BOOST = true; bool FRENZY = true; float S = 3.2f; float warSeconds = 0f;
if (!Application.isPlaying) return "not playing";
float wantFactor = UnityEditor.SessionState.GetFloat("botFactor", 1f); RogueAI.Balance.Data.frenzy.dropFactor = wantFactor;
string logPath = "/private/tmp/claude-501/-Users-berkkilic-AIInvasion/1d1b85c0-2280-4972-8c63-3e6c15341b03/scratchpad/" + UnityEditor.SessionState.GetString("botLog", "run-b13-f1.log");
var BFS = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var stats = RogueAI.PlayerStats.Instance; var col = RogueAI.Collector.Instance; var ph = RogueAI.PlayerHealth.Instance; var wallet = RogueAI.Wallet.Instance; var ads = RogueAI.Ads.Instance; var shop = RogueAI.Shop.Instance; var frenzy = RogueAI.FrenzyRoom.Instance; var supply = RogueAI.SupplyDrop.Instance;
if (stats == null || col == null || ph == null || wallet == null || ads == null || shop == null) return "not ready";
if (stats.Form != 0 || wallet.Scrap != 0 || !shop.DoubleScrap) return "not a fresh boosted save: form " + stats.Form + " scrap " + wallet.Scrap + " double " + shop.DoubleScrap;
if (stats.EvolveCost != 120 || stats.CostAt(RogueAI.StatType.Capacity, 44) != 203878) return "prices are not the final ones: " + stats.CostAt(RogueAI.StatType.Capacity, 44);
Application.runInBackground = true;
System.IO.File.WriteAllText(logPath, "");
System.Action<string> W = s => System.IO.File.AppendAllText(logPath, s + "\n");
int runId = UnityEditor.SessionState.GetInt("testRunId", 0) + 1; UnityEditor.SessionState.SetInt("testRunId", runId);
var joy = UnityEngine.Object.FindFirstObjectByType<RogueAI.VirtualJoystick>(); if (joy != null) joy.enabled = false;
var dirF = typeof(RogueAI.VirtualJoystick).GetField("<Direction>k__BackingField", BFS);
if (dirF == null) return "no joystick field";
int x0 = Mathf.FloorToInt(RogueAI.Territory.MinX), z0 = Mathf.FloorToInt(RogueAI.Territory.MinZ);
int GW = Mathf.CeilToInt(RogueAI.Territory.MaxX) - x0, GH = Mathf.CeilToInt(RogueAI.Territory.MaxZ) - z0;
bool[,] blk = new bool[GW, GH]; bool[,] inRoom = new bool[GW, GH]; bool roomOpen = false; var gateAt = new RogueAI.Territory.Door[GW, GH];
var frRoom = RogueAI.Territory.FrenzyRoom; int nb = 0;
for (int i = 0; i < GW; i++) for (int j = 0; j < GH; j++) {
  float cx = x0 + i + 0.5f, cz = z0 + j + 0.5f; bool b = false; RogueAI.Territory.Door gate = null;
  foreach (var d in RogueAI.Territory.Doors) if ((d.gated || d.frenzy) && d.Contains(cx, cz)) gate = d;
  if (gate != null) gateAt[i, j] = gate;
  else {
    b = RogueAI.Territory.IsWall(cx, cz);
    if (!b && cx * cx + cz * cz > 9f) foreach (var c in Physics.OverlapSphere(new Vector3(cx, 0.6f, cz), 0.4f, ~0, QueryTriggerInteraction.Ignore)) {
      if (c.transform.IsChildOf(col.transform)) continue;
      if (c.GetComponentInParent<RogueAI.Enemy>() != null || c.GetComponentInParent<RogueAI.Pickup>() != null || c.GetComponentInParent<RogueAI.RankGate>() != null) continue;
      b = true; break; }
  }
  if (frRoom != null && cx > frRoom.xMin - 1f && cx < frRoom.xMax + 1f && cz > frRoom.zMin - 1.5f) { if (!FRENZY) b = true; else if (frRoom.Contains(new Vector3(cx, 0f, cz))) inRoom[i, j] = true; }
  blk[i, j] = b; if (b) nb++;
}
System.Func<int, int, bool> CB = (i, j) => { if (i < 0 || j < 0 || i >= GW || j >= GH) return true; if (blk[i, j]) return true; if (inRoom[i, j] && !roomOpen) return true; var g = gateAt[i, j]; return g != null && g.locked; };
System.Func<float, float, bool> B = (x, z) => CB(Mathf.FloorToInt(x) - x0, Mathf.FloorToInt(z) - z0);
System.Func<Vector3, Vector3, bool> los = (a, b) => { float dx = b.x - a.x, dz = b.z - a.z; float len = Mathf.Sqrt(dx * dx + dz * dz); if (len < 0.05f) return true; int n = Mathf.CeilToInt(len / 0.3f); float px = -dz / len * 0.55f, pz = dx / len * 0.55f;
  for (int s = 0; s <= n; s++) { float t = (float)s / n; float x = a.x + dx * t, z = a.z + dz * t; if (B(x, z)) return false; if (t * len > 0.7f && (B(x + px, z + pz) || B(x - px, z - pz))) return false; } return true; };
int[,] dist = new int[GW, GH]; int fieldKey = -1; int[] queue = new int[GW * GH];
System.Action<Vector3> field = g0 => {
  int gi = Mathf.Clamp(Mathf.FloorToInt(g0.x) - x0, 0, GW - 1), gj = Mathf.Clamp(Mathf.FloorToInt(g0.z) - z0, 0, GH - 1); int locks = 0; foreach (var d in RogueAI.Territory.Doors) if (d.gated && d.locked) locks++;
  int key = gi * 1000 + gj + locks * 1000000 + (roomOpen ? 500000000 : 0); if (key == fieldKey) return; fieldKey = key;
  for (int i = 0; i < GW; i++) for (int j = 0; j < GH; j++) dist[i, j] = int.MaxValue;
  int head = 0, tail = 0; dist[gi, gj] = 0; queue[tail++] = gi * 1000 + gj;
  while (head < tail) { int k = queue[head++]; int i = k / 1000, j = k % 1000; int dn = dist[i, j] + 1;
    for (int a = -1; a <= 1; a++) for (int c = -1; c <= 1; c++) { if (a == 0 && c == 0) continue; int ni = i + a, nj = j + c; if (ni < 0 || nj < 0 || ni >= GW || nj >= GH) continue; if (dist[ni, nj] != int.MaxValue) continue;
      if (CB(ni, nj)) continue; if (a != 0 && c != 0 && (CB(i + a, j) || CB(i, j + c))) continue; dist[ni, nj] = dn; queue[tail++] = ni * 1000 + nj; } }
};
System.Func<Vector3, Vector3, Vector3> steer = (p0, g1) => {
  if (los(p0, g1)) return g1 - p0;
  field(g1);
  int ci = Mathf.Clamp(Mathf.FloorToInt(p0.x) - x0, 0, GW - 1), cj = Mathf.Clamp(Mathf.FloorToInt(p0.z) - z0, 0, GH - 1);
  Vector3 bestP = p0; bool have = false;
  for (int step = 0; step < 16; step++) {
    int bi = -1, bj = -1; int bd = dist[ci, cj];
    for (int a = -1; a <= 1; a++) for (int c = -1; c <= 1; c++) { if (a == 0 && c == 0) continue; int ni = ci + a, nj = cj + c; if (ni < 0 || nj < 0 || ni >= GW || nj >= GH) continue; if (dist[ni, nj] >= bd) continue;
      if (a != 0 && c != 0 && (CB(ci + a, cj) || CB(ci, cj + c))) continue; bd = dist[ni, nj]; bi = ni; bj = nj; }
    if (bi < 0) break; ci = bi; cj = bj; var cp = new Vector3(x0 + ci + 0.5f, 0f, z0 + cj + 0.5f);
    if (!have || los(p0, cp)) { bestP = cp; have = true; } else break;
  }
  return have ? bestP - p0 : g1 - p0;
};
field(Vector3.zero);
int reach = 0; for (int i = 0; i < GW; i++) for (int j = 0; j < GH; j++) if (dist[i, j] != int.MaxValue) reach++;
Time.maximumDeltaTime = 0.34f;
float t0 = Time.time; double real0 = UnityEditor.EditorApplication.timeSinceStartup; float formAt = t0; int lastForm = stats.Form;
int deaths = 0, exc = 0, frames = 0, stuck = 0, decideIn = 0; long banked = 0; int lastScrap = wallet.Scrap;
var adCount = new System.Collections.Generic.Dictionary<string, int>(); System.Action<string> ad = k => { int v; adCount.TryGetValue(k, out v); adCount[k] = v + 1; };
System.Func<string> adText = () => { string s = ""; int tot = 0; foreach (var kv in adCount) { s += kv.Key + " " + kv.Value + ", "; tot += kv.Value; } return "ads " + tot + " (" + s + ")"; };
var black = new System.Collections.Generic.Dictionary<int, float>();
Vector3 goal = Vector3.zero; int kind = 0; RogueAI.Pickup gp = null; RogueAI.Enemy ge = null; float stop = 0.5f;
Vector3 lastPos = col.transform.position, prevPos = lastPos; float lastMoveT = Time.time, sideUntil = 0f; Vector3 sideDir = Vector3.zero; float nextBeat = 60f; float pausedSince = -1f; bool done = false; float finalAt = -1f; bool dailyTried = false; float padSince = -1f, padSkipUntil = 0f;
string formTimes = "";
var frDoor = RogueAI.Territory.FrenzyDoor; bool frWant = false, frRetreat = false, wasInside = false; float frNext = 0f, frGoSince = -1f, frInsideT = 0f, frEnterAt = 0f, lastT = Time.time, frWaitSince = -1f, frBackUntil = 0f; int frVisits = 0, frClears = 0, frDeaths = 0, lastCV = 0, lostLoads = 0, frDecide = 0; double goldCarried = 0, goldBanked = 0, goldLost = 0, goldExpired = 0, goldSeen = 0, frRewards = 0; float dropFactor = Mathf.Max(1f, RogueAI.Balance.Data.frenzy.dropFactor);
Vector3 frFront = frDoor != null ? new Vector3(frDoor.Center.x, 0f, frDoor.zMin - 1.3f) : Vector3.zero; Vector3 frWithin = (frDoor != null && frRoom != null) ? new Vector3(frDoor.Center.x, 0f, frRoom.zMin + 3f) : Vector3.zero;
var gl = new System.Collections.Generic.List<RogueAI.Pickup>(); var gb = new System.Collections.Generic.List<int>(); var gc = new System.Collections.Generic.List<bool>(); var gd = new System.Collections.Generic.List<float>(); var seen = new System.Collections.Generic.HashSet<int>();
System.Func<string> frText = () => "frenzy visits " + frVisits + " clears " + frClears + " deaths inside " + frDeaths + " inside " + (frInsideT / 60f).ToString("0.0") + " min, clear rewards " + frRewards.ToString("0") + ", golden bonus banked " + goldBanked.ToString("0") + " lost " + goldLost.ToString("0") + " expired " + goldExpired.ToString("0") + " carried " + goldCarried.ToString("0") + " seen " + goldSeen.ToString("0");
var hostile = new System.Collections.Generic.List<Vector4>();
System.Func<Vector3, float> danger = p => { float pen = 0f; for (int i = 0; i < hostile.Count; i++) { var h = hostile[i]; float dx = h.x - p.x, dz = h.y - p.z; if (dx * dx + dz * dz < h.z * h.z) pen = Mathf.Max(pen, h.w); } return pen; };
System.Func<Vector3, int> cellKey = p => Mathf.FloorToInt(p.x) * 1000 + Mathf.FloorToInt(p.z);
System.Func<string> lv = () => stats.Level(RogueAI.StatType.Capacity) + "/" + stats.Level(RogueAI.StatType.Range) + "/" + stats.Level(RogueAI.StatType.Speed) + "/" + stats.Level(RogueAI.StatType.Damage) + " arms " + stats.Arms;
W("start boost=" + BOOST + " frenzy=" + FRENZY + " dropFactor=" + dropFactor + " S=" + S + " grid " + GW + "x" + GH + " blocked " + nb + " reachable from dock " + reach + " form " + stats.Form + " scrap " + wallet.Scrap + " mult " + ads.Multiplier + " cores " + RogueAI.Memory.Cores + " doubleScrap " + shop.DoubleScrap + " enemies " + RogueAI.Enemy.Active.Count + " pickups " + RogueAI.Pickup.Active.Count);
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () => {
  if (!Application.isPlaying || done || UnityEditor.SessionState.GetInt("testRunId", 0) != runId) { UnityEditor.EditorApplication.update -= cb; dirF.SetValue(null, Vector2.zero); if (joy != null) joy.enabled = true; return; }
  try {
    frames++;
    if (ads.Playing) return;
    if (ads.DeathPrompt) { if (frenzy != null && frenzy.Inside) { frDeaths++; frNext = Time.time + 240f; } if (BOOST) { string rk = ads.KeepLoadOffer ? "frenzy_keep_load" : "revive"; ads.AcceptRevive(); ad(rk); W((Time.time - t0).ToString("0") + "s destroyed by " + ph.DestroyedBy + ", revived with an ad; form " + stats.Form + " L" + stats.RobotLevel); deaths++; } else ads.DeclineRevive(); return; }
    if (ads.KeepPrompt) { if (BOOST) { ads.AcceptKeep(); ad("boost_keep"); } else ads.DeclineKeep(); return; }
    if (shop.OfferUp >= 0) shop.CloseOffer();
    if (frenzy != null && frenzy.CardUp) { if (FRENZY && frWant) frenzy.Accept(); else frenzy.Decline(); }
    if (frenzy != null && frenzy.ClearCardUp) { int cr = frenzy.ClearReward; frClears++; frRewards += cr; W((Time.time - t0).ToString("0") + "s FRENZY CLEARED stage " + frenzy.ClearedStage + " reward " + cr + " next level " + frenzy.NextLevel + " robot L" + stats.RobotLevel + " form " + stats.Form + "; " + frText()); if (BOOST) { frenzy.DoubleClear(); if (ads.Playing) { ad("frenzy_clear"); frRewards += cr; } } if (frenzy.ClearCardUp) frenzy.CloseClearCard(); return; }
    if (RogueAI.Rating.Showing != RogueAI.Rating.Stage.Hidden) RogueAI.Rating.Close();
    if (Time.timeScale == 0f) { if (pausedSince < 0f) pausedSince = Time.unscaledTime; else if (Time.unscaledTime - pausedSince > 6f) { W("WARN paused 6 s with no known prompt; resuming"); Time.timeScale = S; pausedSince = -1f; } return; }
    pausedSince = -1f;
    if (Time.timeScale != S) Time.timeScale = S;
    float T = Time.time - t0; Vector3 pos = col.transform.position; pos.y = 0f;
    if ((pos - prevPos).magnitude > 12f) { if (pos.magnitude < 3f) { deaths++; W(T.ToString("0") + "s destroyed by " + ph.DestroyedBy + ", back at the dock; form " + stats.Form + " L" + stats.RobotLevel); } kind = 0; }
    prevPos = pos;
    int gain = wallet.Scrap - lastScrap; if (gain > 0) banked += gain;
    lastScrap = wallet.Scrap;
    bool atDock = RogueAI.HomeDock.PlayerInRange;
    bool inFr = FRENZY && frenzy != null && frenzy.Inside; roomOpen = FRENZY && frDoor != null && !frDoor.locked;
    if (inFr) frInsideT += Mathf.Min(1f, Time.time - lastT); lastT = Time.time;
    if (inFr && !wasInside) { frVisits++; frEnterAt = Time.time; W(T.ToString("0") + "s frenzy IN: stage " + RogueAI.FrenzyRoom.Stage + " room level " + frenzy.Level + " robot L" + stats.RobotLevel + " form " + stats.Form + " left " + frenzy.Left + " load " + col.Filled + "/" + stats.Capacity); }
    if (!inFr && wasInside) W(T.ToString("0") + "s frenzy OUT after " + (Time.time - frEnterAt).ToString("0") + " s: left " + frenzy.Left + " cleared " + frenzy.Cleared + " load " + col.Filled + "/" + stats.Capacity + " worth " + col.CarriedValue + " hp " + (ph.Current / Mathf.Max(1, ph.Max)).ToString("0.00"));
    wasInside = inFr;
    if (FRENZY && frDoor != null && dropFactor > 1.001f && (inFr || gl.Count > 0 || (pos - frDoor.Center).magnitude < 25f)) {
      for (int i = gl.Count - 1; i >= 0; i--) { var q = gl[i]; if (q == null) { if (gc[i] || gd[i] <= stats.Range + 1.5f) goldCarried += gb[i]; else goldExpired += gb[i]; gl.RemoveAt(i); gb.RemoveAt(i); gc.RemoveAt(i); gd.RemoveAt(i); } else { gc[i] = q.IsClaimedBy(col); Vector3 qq = q.transform.position; qq.y = 0f; gd[i] = (qq - pos).magnitude; } }
      var pk0 = RogueAI.Pickup.Active; for (int i = 0; i < pk0.Count; i++) { var q = pk0[i]; if (q == null || !q.name.StartsWith("Golden")) continue; if (seen.Add(q.GetInstanceID())) { Vector3 qq = q.transform.position; qq.y = 0f; int bonus = q.Value - Mathf.RoundToInt(q.Value / dropFactor); gl.Add(q); gb.Add(bonus); gc.Add(q.IsClaimedBy(col)); gd.Add((qq - pos).magnitude); goldSeen += bonus; } }
    }
    int cv = col.CarriedValue;
    if (cv == 0 && lastCV > 0) { float expect = lastCV * RogueAI.Memory.ScrapValue * ads.BankMultiplier; if (gain >= expect * 0.5f) goldBanked += goldCarried * RogueAI.Memory.ScrapValue * ads.BankMultiplier; else { goldLost += goldCarried; lostLoads++; W(T.ToString("0") + "s load worth " + lastCV + " gone without banking (golden bonus in it " + goldCarried.ToString("0") + ")"); } goldCarried = 0; }
    lastCV = cv;
    if (stats.Form != lastForm) { formTimes += " form" + lastForm + "=" + ((Time.time - formAt) / 60f).ToString("0.0") + "min"; W(T.ToString("0") + "s EVOLVED to " + stats.FormName + " after " + ((Time.time - formAt) / 60f).ToString("0.0") + " min in the last form; total " + (T / 60f).ToString("0.0") + " min; deaths " + deaths + "; " + adText() + "; levels " + lv() + " cores " + RogueAI.Memory.Cores + " banked " + banked + "; " + frText()); lastForm = stats.Form; formAt = Time.time; if (stats.IsFinalForm) finalAt = Time.time; }
    if (T >= nextBeat) { nextBeat += 60f; double real = UnityEditor.EditorApplication.timeSinceStartup - real0; W(T.ToString("0") + "s beat form " + stats.Form + " L" + stats.RobotLevel + " lv " + lv() + " scrap " + wallet.Scrap + " banked " + banked + " x" + ads.Multiplier.ToString("0.#") + " hp " + (ph.Current / Mathf.Max(1, ph.Max)).ToString("0.00") + " load " + col.Filled + "/" + stats.Capacity + " deaths " + deaths + " " + adText() + " fr " + frVisits + "/" + frClears + " gold " + goldBanked.ToString("0") + " kind " + kind + " pos " + pos.x.ToString("0") + "," + pos.z.ToString("0") + " real " + real.ToString("0") + "s speed x" + (T / real).ToString("0.0") + " fps " + (frames / real).ToString("0.0") + " exc " + exc); }
    if (atDock) {
      for (int guard = 0; guard < 500; guard++) {
        int best = -1; int bestCost = int.MaxValue;
        for (int i = 0; i < 4; i++) { var st = (RogueAI.StatType)i; if (stats.IsMaxed(st)) continue; int c = stats.Cost(st); if (c < bestCost) { bestCost = c; best = i; } }
        if (!stats.ArmsMaxed && stats.Arms <= stats.Form + 1 && (best < 0 || stats.ArmCost < (long)bestCost * 6) && wallet.Scrap >= stats.ArmCost && stats.TryBuyArm()) continue;
        if (stats.CanEvolve) { if (wallet.Scrap >= stats.EvolveCost && stats.TryEvolve()) continue; break; }
        if (best >= 0 && wallet.Scrap >= bestCost && stats.TryUpgrade((RogueAI.StatType)best)) continue;
        break;
      }
      lastScrap = wallet.Scrap;
      if (frames % 8 == 0) {
        if (RogueAI.Memory.Unlocked) for (int guard = 0; guard < 20; guard++) {
          var ma = RogueAI.Memory.Up.ScrapSense; var mb = RogueAI.Memory.Up.DeepTank;
          var pick = (RogueAI.Memory.Maxed(ma) || (!RogueAI.Memory.Maxed(mb) && RogueAI.Memory.Cost(mb) < RogueAI.Memory.Cost(ma))) ? mb : ma;
          if (!RogueAI.Memory.CanBuy(pick)) break; RogueAI.Memory.Buy(pick); W(T.ToString("0") + "s memory: " + RogueAI.Memory.Id(pick) + " level " + RogueAI.Memory.Level(pick));
        }
        foreach (var e in RogueAI.Missions.Dailies.ToArray()) { if (RogueAI.Missions.Claimable(e)) { RogueAI.Missions.Claim(e); W(T.ToString("0") + "s mission claimed: " + e.def.id); } if (BOOST && RogueAI.Missions.CanDouble(e)) { RogueAI.Missions.Double(e); if (ads.Playing) ad("mission"); return; } }
        foreach (var e in RogueAI.Missions.Goals.ToArray()) { if (RogueAI.Missions.Claimable(e)) { RogueAI.Missions.Claim(e); W(T.ToString("0") + "s goal claimed: " + e.def.id); } if (BOOST && RogueAI.Missions.CanDouble(e)) { RogueAI.Missions.Double(e); if (ads.Playing) ad("mission"); return; } }
        lastScrap = wallet.Scrap;
      }
      if (BOOST) {
        if (ads.HaulOffer > 0) { ads.WatchHaul(); if (ads.Playing) ad("haul"); return; }
        if (!ads.BoostAtTop || ads.BoostSecondsLeft < 100f) { ads.WatchBoost(); if (ads.Playing) ad("boost"); return; }
        if (!dailyTried && RogueAI.Memory.Unlocked && RogueAI.Memory.DailyCoreReady) { dailyTried = true; RogueAI.Memory.WatchDailyCore(); if (ads.Playing) ad("daily_core"); return; }
      }
    } else if (BOOST && supply != null) {
      if (supply.FlashActive) { supply.ClaimFlash(); if (ads.Playing) ad("supply_flash"); return; }
      if (supply.PadReady && supply.PlayerOnPad) { supply.ClaimPad(); if (ads.Playing) ad("supply_pad"); return; }
    }
    bool allMax = stats.IsFinalForm && stats.ArmsMaxed; if (allMax) for (int i = 0; i < 4; i++) if (!stats.IsMaxed((RogueAI.StatType)i)) allMax = false;
    if (allMax || (finalAt > 0f && Time.time - finalAt > warSeconds)) {
      long owed = 0; for (int i = 0; i < 4; i++) { var st = (RogueAI.StatType)i; for (int l = stats.Level(st); l < stats.LevelCap; l++) owed += stats.CostAt(st, l); }
      W("END " + (allMax ? "everything maxed" : "stopped in the final form") + " at " + (T / 60f).ToString("0.0") + " min;" + formTimes + " final form so far " + ((Time.time - finalAt) / 60f).ToString("0.0") + " min; levels " + lv() + "; still to pay for max " + owed + " (wallet " + wallet.Scrap + "); banked in all " + banked + "; deaths " + deaths + "; " + adText() + "; real " + (UnityEditor.EditorApplication.timeSinceStartup - real0).ToString("0") + " s; exc " + exc + "; " + frText() + " loads lost " + lostLoads);
      done = true; Time.timeScale = 1f; dirF.SetValue(null, Vector2.zero); return; }
    float hpShare = ph.Current / Mathf.Max(1, ph.Max);
    if (inFr && hpShare < 0.5f) frRetreat = true;
    if (frRetreat && !inFr && hpShare >= (atDock ? 0.95f : 0.9f)) frRetreat = false;
    bool home = col.Filled >= stats.Capacity || hpShare < 0.4f || (atDock && hpShare < 0.95f) || (atDock && col.Carried > 0) || frRetreat;
    bool frOk = FRENZY && frenzy != null && frDoor != null && frRoom != null && !home && !inFr && Time.time >= frNext && !frenzy.Cleared && stats.Form >= 1;
    if (!frWant) { if (frOk && hpShare > 0.9f && col.Filled < stats.Capacity * 0.35f) { frWant = true; frGoSince = Time.time; frWaitSince = -1f; field(frFront); int ci0 = Mathf.Clamp(Mathf.FloorToInt(pos.x) - x0, 0, GW - 1), cj0 = Mathf.Clamp(Mathf.FloorToInt(pos.z) - z0, 0, GH - 1); if (dist[ci0, cj0] == int.MaxValue) { frWant = false; frNext = Time.time + 120f; } } }
    else if (!frOk || hpShare < 0.6f || col.Filled > stats.Capacity * 0.8f) frWant = false;
    bool wantPad = BOOST && supply != null && supply.PadReady && !home && !inFr && !frWant && hpShare > 0.6f && Time.time > padSkipUntil;
    if (!wantPad) padSince = -1f;
    if (kind == 1 && (gp == null || gp.Claimed)) kind = 0;
    if (kind == 2 && (ge == null || ge.IsDead)) kind = 0;
    if (home) { goal = Vector3.zero; kind = 3; stop = 0.9f; }
    else if (inFr) {
      if ((kind != 1 && kind != 2) || --frDecide <= 0) {
        frDecide = 3; float bs = 1e9f; int bk2 = 0; RogueAI.Pickup bp2 = null; RogueAI.Enemy be2 = null; Vector3 bg2 = pos; bool others = false;
        var en2 = RogueAI.Enemy.Active;
        for (int i = 0; i < en2.Count; i++) { var e = en2[i]; if (e == null || e.IsDead || e.Def == null || !e.Def.frenzy) continue; if (!e.Def.IsBoss && !e.Def.IsVault) { others = true; break; } }
        for (int i = 0; i < en2.Count; i++) { var e = en2[i]; if (e == null || e.IsDead || e.Def == null || !e.Def.frenzy) continue; Vector3 ep = e.transform.position; ep.y = 0f; float u; if (black.TryGetValue(cellKey(ep), out u) && u > Time.time) continue;
          float score = (ep - pos).magnitude + 4f + (e.Def.IsBoss ? (others ? 200f : 30f) : e.Def.IsVault ? (others ? 100f : 0f) : 0f); if (score < bs) { bs = score; be2 = e; bp2 = null; bg2 = ep; bk2 = 2; } }
        if (col.Filled < stats.Capacity) { var pk2 = RogueAI.Pickup.Active; for (int i = 0; i < pk2.Count; i++) { var p = pk2[i]; if (p == null || p.Claimed || p.Rank > stats.Rank) continue; Vector3 pp = p.transform.position; pp.y = 0f; if (!RogueAI.FrenzyRoom.Contains(pp)) continue; float u; if (black.TryGetValue(cellKey(pp), out u) && u > Time.time) continue;
          float score = (pp - pos).magnitude; if (score < bs) { bs = score; bp2 = p; be2 = null; bg2 = pp; bk2 = 1; } } }
        if (bk2 == 0) { goal = Vector3.zero; kind = 3; stop = 0.9f; frNext = Time.time + 5f; }
        else { goal = bg2; kind = bk2; gp = bp2; ge = be2; stop = bk2 == 2 ? Mathf.Max(1.2f, stats.Range * 0.7f) : 0.3f; }
      }
    }
    else if (frWant) {
      goal = Time.time < frBackUntil ? frFront - new Vector3(0f, 0f, 7.5f) : roomOpen ? frWithin : frFront; kind = 6; stop = 0.35f;
      if (!roomOpen && Time.time >= frBackUntil && (goal - pos).magnitude <= 0.6f) { if (frWaitSince < 0f) frWaitSince = Time.time; else if (Time.time - frWaitSince > 1.5f) { frBackUntil = Time.time + 3f; frWaitSince = -1f; } } else frWaitSince = -1f;
      if (Time.time - frGoSince > 90f) { frNext = Time.time + 300f; frWant = false; W(T.ToString("0") + "s frenzy door not entered in 90 s; skipping it for 5 min"); }
    }
    else if (wantPad) { goal = RogueAI.SupplyDrop.PadPosition; goal.y = 0f; kind = 4; stop = 0.4f; if (padSince < 0f) padSince = Time.time; else if (Time.time - padSince > 40f) { padSkipUntil = Time.time + 180f; W(T.ToString("0") + "s pad not reached or not paid in 40 s; skipping it for 3 min"); } }
    else if (kind == 0 || kind == 3 || kind == 4 || kind == 5 || kind == 6 || --decideIn <= 0) {
      decideIn = 4; hostile.Clear();
      var en = RogueAI.Enemy.Active;
      for (int i = 0; i < en.Count; i++) { var h = en[i]; if (h == null || h.IsDead || h.Def == null || h.Def.passive) continue; float pen = h.Def.IsBoss ? (RogueAI.Balance.RobotLevel >= h.Level + 8 ? 0f : 400f) : h.Gap >= 6 ? 150f : h.Gap >= 3 ? 60f : (h.Def.IsWarden ? 40f : 0f); if (pen > 0f) hostile.Add(new Vector4(h.transform.position.x, h.transform.position.z, h.Def.aggroRadius + 2.5f, pen)); }
      float bestScore = 1e9f; int bk = 5; RogueAI.Pickup bp = null; RogueAI.Enemy be = null; Vector3 bg = pos;
      var pk = RogueAI.Pickup.Active;
      for (int i = 0; i < pk.Count; i++) { var p = pk[i]; if (p == null || p.Claimed || p.Cache != null || p.Rank > stats.Rank) continue; if (p.Rank < stats.Rank && !p.IgnoreCapacity) continue;
        Vector3 pp = p.transform.position; pp.y = 0f; if (RogueAI.FrenzyRoom.Contains(pp)) continue; float d = (pp - pos).magnitude; if (d >= bestScore) continue; float u; if (black.TryGetValue(cellKey(pp), out u) && u > Time.time) continue;
        float score = d + danger(pp); if (score < bestScore) { bestScore = score; bp = p; be = null; bg = pp; bk = 1; } }
      if (bestScore > 14f) for (int i = 0; i < en.Count; i++) { var e = en[i]; if (e == null || e.IsDead || e.Def == null || e.Def.rank != stats.Rank || e.Def.IsBoss || e.Def.IsVault || e.Def.IsWarden || e.Gap > 2) continue;
        Vector3 ep = e.transform.position; ep.y = 0f; if (RogueAI.FrenzyRoom.Contains(ep)) continue; float u; if (black.TryGetValue(cellKey(ep), out u) && u > Time.time) continue;
        float score = (ep - pos).magnitude + 6f + danger(ep); if (score < bestScore) { bestScore = score; be = e; bp = null; bg = ep; bk = 2; } }
      if (bk == 5) { float rd = 1e9f; foreach (var r in RogueAI.Territory.Rooms) if (r.rank == stats.Rank) { float d = (r.Center - pos).magnitude; if (d < rd) { rd = d; bg = r.Center; } } }
      goal = bg; kind = bk; gp = bp; ge = be; stop = bk == 2 ? Mathf.Max(1.2f, stats.Range * 0.7f) : bk == 5 ? 2f : 0.3f;
    }
    Vector3 to = goal - pos; to.y = 0f; Vector3 dir = Vector3.zero;
    bool arrived = to.magnitude <= stop || (kind == 3 && atDock) || (kind == 4 && supply != null && supply.PlayerOnPad);
    if (!arrived) { dir = steer(pos, goal); dir.y = 0f; dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.zero; }
    if (dir == Vector3.zero || (pos - lastPos).magnitude > 0.5f) { lastPos = pos; lastMoveT = Time.time; if (dir != Vector3.zero) stuck = 0; }
    else if (Time.time - lastMoveT > 1.5f) { stuck++; lastMoveT = Time.time; sideDir = new Vector3(-dir.z, 0f, dir.x) * (UnityEngine.Random.value < 0.5f ? 1f : -1f); sideUntil = Time.time + 0.8f;
      if (stuck >= 3) { stuck = 0; if (kind == 1 || kind == 2) { black[cellKey(goal)] = Time.time + 30f; kind = 0; } } }
    if (Time.time < sideUntil) dir = (sideDir + dir * 0.4f).normalized;
    dirF.SetValue(null, new Vector2(dir.x, dir.z));
  } catch (System.Exception ex) { exc++; if (exc <= 25) W("EX " + ex); if (exc > 3000) { done = true; W("END too many exceptions"); } }
};
UnityEditor.EditorApplication.update += cb;
return "bot started run " + runId + " blocked " + nb + " reachable " + reach + " of " + (GW * GH);