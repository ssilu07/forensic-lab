using System; using System.Collections; using System.IO; using System.Linq; using ForensicLab.Core; using ForensicLab.CrimeScene; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class TmpVerify {
  static string Dir=>Environment.GetEnvironmentVariable("FL_SHOTS"); static int fails=0;
  static void C(string n,bool ok){ if(!ok)fails++; Debug.Log("VERIFY "+(ok?"PASS ":"FAIL ")+n); }
  static T F<T>() where T:UnityEngine.Object => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include).First();
  static float Shot(Camera c,string n){ var rt=new RenderTexture(960,540,24); var o=c.targetTexture; c.targetTexture=rt; c.Render(); RenderTexture.active=rt; var t=new Texture2D(960,540,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,960,540),0,0); t.Apply(); RenderTexture.active=null; c.targetTexture=o; File.WriteAllBytes(Dir+"/"+n+".png",t.EncodeToPNG()); float s=0; foreach(var p in t.GetPixels()) s+=p.grayscale; s/=960*540; Debug.Log("VERIFY LUM "+n+" "+s.ToString("F3")); return s; }
  public static void Run(){
    QualitySettings.SetQualityLevel(0,true); var sc=EditorSceneManager.OpenScene("Assets/Scenes/ForensicLabScene.unity");
    ForensicLab.Editor.ForensicLabSceneBuilder.RefreshCrimeSceneLighting(); ForensicLab.Editor.ForensicLabSceneBuilder.RefreshCrimeSceneLighting();
    C("no duplicate lights",UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Count(l=>l.name.EndsWith("_FrontFill"))==2);
    Debug.Log("VERIFY INFO saved="+EditorSceneManager.SaveScene(sc));
    EditorApplication.playModeStateChanged+=x=>{ if(x==PlayModeStateChange.EnteredPlayMode) new GameObject("T").AddComponent<TmpRunnerHost>().StartCoroutine(Go()); };
    EditorApplication.EnterPlaymode(); }
  static IEnumerator Go(){ string[] keys={"ForensicLab_UnlockedCases","ForensicLab_CompletedCases"}; var had=keys.Select(k=>PlayerPrefs.HasKey(k)).ToArray(); var old=keys.Select(k=>PlayerPrefs.GetString(k)).ToArray(); var inner=Body();
    while(true){ object cur; try{ if(!inner.MoveNext())break; cur=inner.Current;}catch(Exception e){C("exception "+e,false);break;} yield return cur; }
    for(int i=0;i<2;i++){ if(had[i])PlayerPrefs.SetString(keys[i],old[i]); else PlayerPrefs.DeleteKey(keys[i]); } PlayerPrefs.Save(); Debug.Log("VERIFY DONE fails="+fails); EditorApplication.Exit(fails==0?0:3); }
  static void Look(CrimeSceneToolController t,Vector3 p){ t.sceneCamera.transform.LookAt(p); t.SyncCameraOrientation(); }
  static IEnumerator Body(){
    yield return new WaitForSeconds(.5f); var gm=GameStateManager.Instance; gm.UnlockAllCasesForPreview(); gm.StartCase("CASE-02",DifficultyMode.GuidedStudent); yield return new WaitForSeconds(1);
    var t=F<CrimeSceneToolController>(); var cam=t.sceneCamera; var its=UnityEngine.Object.FindObjectsByType<EvidenceInteractable>(FindObjectsInactive.Include); Func<string,EvidenceInteractable> ev=id=>its.First(i=>i.evidenceId==id);
    string[] loc={"lab4b","vault","dock"}, tgt={"ev_ransom_note","ev_fingerprint_beaker","ev_dock_logbook"};
    for(int i=0;i<3;i++){ gm.SetCrimeSceneLocation(loc[i]); t.SelectTool(CrimeSceneTool.Flashlight); yield return new WaitForSeconds(.4f); Shot(cam,"N_wide"+i); var p0=cam.transform.position; cam.transform.position=ev(tgt[i]).transform.position+new Vector3(0,.8f,-1.3f); Look(t,ev(tgt[i]).transform.position); yield return new WaitForSeconds(.3f); Shot(cam,"N_clue"+i); cam.transform.position=p0; }
    gm.SetCrimeSceneLocation("lab4b"); var lum=its.First(i=>i.requiresLuminolReveal); Look(t,lum.transform.position); t.SelectTool(CrimeSceneTool.UVLight); yield return new WaitForSeconds(.4f);
    C("trail hidden without luminol",!lum.isDiscovered); Shot(cam,"N_uv_nospray"); lum.ApplyLuminolSpray(); yield return new WaitForSeconds(.6f); C("UV reveals sprayed trail",lum.isDiscovered); Shot(cam,"N_uv_spray");
    var vol=gm.crimeSceneRoot.transform.Find("CrimeSceneExposure").GetComponent<Volume>();
    foreach(var ph in new[]{GamePhase.ForensicLabState,GamePhase.InterrogationState,GamePhase.DeductionBoardState}){ gm.TransitionToPhase(ph); yield return null; yield return null; C(ph+" not affected",!vol.isActiveAndEnabled&&!gm.crimeSceneRoot.activeInHierarchy); }
  }
}
