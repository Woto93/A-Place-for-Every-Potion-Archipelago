using System;
using System.Collections.Generic;
using HarmonyLib;
internal static class CompletionChecks {
 static readonly Dictionary<int,int> filled=new();
 static readonly int[] counts=new int[52];
 static ApClient client; static Action<string> log; static bool ready;
 static object Read(object o,string name)=>o?.GetType().GetProperty(name)?.GetValue(o);
 static int Section(int uid){int f=(uid-10000000)/100000,s=(uid-10000000)/10000%10,n=uid%10000;return f>=1&&f<=13&&s>=1&&s<=4&&n>=1&&n<=80?(f-1)*4+s-1:-1;}
 public static void Begin(){ready=false;filled.Clear();Array.Clear(counts,0,counts.Length);}
 public static void Initialize(object pop,ApClient c,Action<string> writer){Begin();client=c;log=writer;try{
  var method=AccessTools.Method(pop.GetType(),"TryGetSlot");int indexed=0;
  for(int f=1;f<=13;f++)for(int s=1;s<=4;s++)for(int n=1;n<=80;n++){
   int uid=10000000+f*100000+s*10000+n;var args=new object[]{uid,null};
   if(!(bool)method.Invoke(pop,args)||args[1]==null)continue;indexed++;
   if(Read(args[1],"IsCorrectlyFilled") is bool correct && correct)Update(args[1],true);
  }
  ready=indexed==4160;log("COMPLETION BASELINE slots="+indexed+" filled="+filled.Count+" ready="+ready);Recheck();
 }catch(Exception e){ready=false;log("COMPLETION BASELINE ERROR "+e);}}
 static int Update(object slot,bool correct){
  if(!(Read(slot,"Uid") is int uid))return -1;int section=Section(uid);if(section<0)return -1;
  if(filled.Remove(uid))counts[section]--;
  if(correct && Read(Read(slot,"Potion"),"Uid") is int potion && potion/1000000==section/4+1 && potion/100000%10==section%4+1 && potion%100000>=1 && potion%100000<=80){filled[uid]=potion;counts[section]++;}
  return section;
 }
 public static void Changed(object slot,bool correct){if(!ready)return;try{int s=Update(slot,correct);if(s>=0){Evaluate(s);Milestones();}}catch(Exception e){log("COMPLETION EVENT ERROR "+e);}}
 static bool Complete(int s){if(counts[s]!=80)return false;var unique=new HashSet<int>();int f=s/4+1,j=s%4+1;for(int n=1;n<=80;n++){int uid=10000000+f*100000+j*10000+n;if(!filled.TryGetValue(uid,out int potion)||!unique.Add(potion)||!ColorUnlock.CompletionAllowed(potion))return false;}return true;}
 static void Evaluate(int s){if(!Complete(s))return;client.ObserveCompletion(160000001L+s);int start=s/4*4;for(int i=start;i<start+4;i++)if(!Complete(i))return;client.ObserveCompletion(160000101L+s/4);}
 static void Milestones(){if(client==null)return;var unique=new HashSet<int>();foreach(int potion in filled.Values)if(ColorUnlock.CompletionAllowed(potion))unique.Add(potion);foreach(int potion in unique){client.ObserveMixed(potion);client.Observe(potion);}client.ObserveMilestones(unique.Count);
 for(int half=0;half<2;half++){bool done=true;for(int f=0;f<13;f++)for(int j=0;j<2;j++)if(!Complete(f*4+half*2+j))done=false;if(done)client.ObserveCompletion(172000001L+half);}}
 public static void Recheck(){if(!ready)return;try{for(int s=0;s<52;s++)if(counts[s]==80)Evaluate(s);Milestones();}catch(Exception e){log("COMPLETION RECHECK ERROR "+e);}}
}
