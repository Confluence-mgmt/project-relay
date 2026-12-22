using System; using System.Collections.Generic;
namespace Relay.Sim {
public static class Tune {
  public static int GateHp=int.Parse(Environment.GetEnvironmentVariable("GATE")??"3000");
  public static int[] Cost={400,400,400,400,400,400}; public static int RankHp=25, RankBp=200;
  public static int DeathBase=5, DeathEvery=90, DeathMax=15;
  public static bool HalfMiss=false; public static bool Price=false; public static int PriceDiv=4, PriceMin=60, PriceMax=300;
  public static int MarkLocal=0, MarkLast=0;
  public static double CampHp=1, CampDmg=1; public static int CampBp=0; public static int Heal=12;
  public static int Stagger=0; public static int StaggerBp=20000; public static int[] StagEnd=new int[40];
  public static bool Tells=false; public static int Ring=7000, Patience=60, FangStart=1800, Chase=3000; public static bool NewLeash=false;
  public static int[] GateMark=new int[20];
  public static long GoldGates,GoldBounty,GoldHalf;
  public static long[] B=new long[6]; public static int[] Fight=new int[6]; public static List<(int Seat,int Gold,int Kind)> Wait=new List<(int,int,int)>(); public static int Shut, Kills;
  public static void Reset(){Array.Clear(B,0,6);for(int i=0;i<6;i++)Fight[i]=-999;Wait.Clear();Shut=Kills=0;Array.Clear(StagEnd,0,40);Array.Clear(GateMark,0,20);GoldGates=GoldBounty=GoldHalf=0;}
}}
