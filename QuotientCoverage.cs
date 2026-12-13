using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

// Compile with OddStarTarget.cs. See paper.tex for the two projections.
public class QuotientCoverage{
 const int Cap=24;
 class Tree {
  public int n;
  public int[] g=new int[Cap], pa=new int[Cap], sizes=new int[Cap], order=new int[Cap];
  ulong[,] child=new ulong[Cap,Cap];
  public void set(int u,int v){g[u]|=1<<v;g[v]|=1<<u;}
  public void clear(int u,int v){g[u]^=1<<v;g[v]^=1<<u;}
  public void init(int[] p){
   n=p.Length; Array.Clear(g);
   for(int i=1;i<n;i++)set(i,p[i]);
  }
  public ulong key(){
    int k=1;order[0]=0;pa[0]=30;
    for(int j=0;j<n;j++){
     int x=order[j];
     for(int w=g[x]&~(1<<pa[x]);w!=0;w&=w-1){
      int y=BitOperations.TrailingZeroCount((uint)w);
      pa[y]=x;order[k++]=y;
     }
    }
    int cent=-1,other=-1;
    for(int j=n-1;j>=0;j--){
     int x=order[j],a=1;
     for(int w=g[x]&~(1<<pa[x]);w!=0;w&=w-1)a+=sizes[BitOperations.TrailingZeroCount((uint)w)];
     sizes[x]=a;
     if(cent<0&&a*2>=n){cent=x;if(2*a==n)other=pa[x];break;}
    }
    if(other<0)return root(cent,30);
    ulong c=root(cent,other),d=root(other,cent);
    return (Math.Max(c,d)<<n)|Math.Min(c,d);
  }
  public ulong root(int x,int p){
    int k=0;
    for(int w=g[x]&~(1<<p);w!=0;w&=w-1){
     int y=BitOperations.TrailingZeroCount((uint)w);
     ulong r=root(y,x);
     int i=k++;while(i>0&&child[x,i-1]>r){child[x,i]=child[x,i-1];i--;}
     child[x,i]=r;
    }
    ulong c=1;
    for(int i=0;i<k;i++){var r=child[x,i];c=(c<<(BitOperations.Log2(r)+1))|r;}
    return c<<1;
  }
 }
 class Rank {
  public ulong shape;
  public int[] a;
  public ulong word;
  public bool cat;
 }
 class Orders{
  Tree t=new Tree();
  int[] a=new int[Cap],grp=new int[Cap];
  public List<Rank> list=new();
  int root(int v){while(grp[v]!=v)v=grp[v];return v;}
  void rec(int d){
   int n=t.n;
   if(d==0){
    ulong x=0,y=0;
    for(int i=1;i<n;i++){x=(x<<4)+(uint)a[i];y=(y<<4)+(uint)(n-1-i-a[i]);}
    if(x>y)return;
    bool ok=true;int rem=0;
    for(int v=0;v<n;v++)if(BitOperations.PopCount((uint)t.g[v])>1)rem|=1<<v;
    for(int v=0;v<n;v++)if(BitOperations.PopCount((uint)(t.g[v]&rem))>2)ok=false;
    list.Add(new Rank{shape=t.key(),a=(int[])a.Clone(),word=x,cat=ok});
    return;
   }
   for(int i=0;i+d<n;i++){
     int u=root(i),v=root(i+d);
     if(u==v)continue;
     grp[u]=v;a[d]=i;t.set(i,i+d);
     rec(d-1);
     grp[u]=u;t.clear(i,i+d);
   }
  }
  public Orders(int size){
    t.n=size;
    for(int i=0;i<size;i++)grp[i]=i;
    rec(size-1);
  }
 }
 int n,q,h,reflect,rev;
 int[] group=new int[Cap];
 Tree full=new Tree();
 Rank r;
 int root(int v){while(group[v]!=v)v=group[v];return v;}
 Dictionary<ulong,string> result;
 HashSet<ulong> wanted;
 int[] starts=new int[Cap];
 void odds(int d){
   if(d<=0){
    var key=full.key();
    if(wanted.Contains(key)&&!result.ContainsKey(key)){
      char[] digits=new char[n-1];
      for(int j=1;j<n;j++)digits[j-1]="0123456789abcdefghijklmn"[starts[j]];
      result.Add(key,r.word.ToString("x").PadLeft(q-1,'0')+"."+reflect+"."+new string(digits));
    }
    return;
   }
   for(int i=0;i<n-d;i++){
    int u=root(i),v=root(i+d);
    if(u==v)continue;
    starts[d]=i;group[u]=v;full.set(i,i+d);odds(d-2);
    group[u]=u;full.clear(i,i+d);
   }
 }
 int rank(int i,int p){
   if(rev==1)i=q-1-i;
   if(p==0)return 2*i;
   if(i>=h)return n;
   return 2*(reflect==1?h-1-i:i)+1;
 }
 void evens(int d){
   if(d<=0){odds(2*h-1);return;}
   int i=r.a[d];
   for(int p=0;p<2;p++){
    int x=rank(i,p),y=rank(i+d,p);
    if(x>=n||y>=n)continue;
    int a=root(x),b=root(y);
    if(a==b)throw new Exception("quotient");
    starts[2*d]=Math.Min(x,y);group[a]=b;full.set(x,y);
    evens(d-1);
    group[a]=a;full.clear(x,y);
   }
 }
 Dictionary<ulong,string> generate(int order,Rank R,HashSet<ulong> need){
    full.n=n=order;q=(n+1)/2;h=n/2;wanted=need;
    r=R;result=new();
    for(int i=0;i<n;i++)group[i]=i;
    // Reflection of the full order realizes reversal of the quotient
    // automatically only at even n with the direct projection.
    for(reflect=0;reflect<=1&&result.Count<need.Count;reflect++){
     for(rev=0;rev<(n%2==1||reflect==1?2:1)&&result.Count<need.Count;rev++)evens(q-1);
    }
    return result;
 }
 public static void Run(int lo,int hi,string stem){
   if(lo<3||hi>Cap)throw new ArgumentException();
   for(int size=lo;size<=hi;size++){
    var watch=System.Diagnostics.Stopwatch.StartNew();
    var samples=new Dictionary<ulong,int[]>();
    object mu=new();
    OddStarTarget.Enumerate(size,pa=>{
     var f=new Tree();f.init(pa);var key=f.key();
     lock(mu)samples.Add(key,(int[])pa.Clone());
    });
    var orders=new Orders((size+1)/2).list;
    var bundles=orders.Where(r=>r.cat).GroupBy(o=>o.shape).Select(g=>g.ToList())
                      .OrderBy(b=>b.Count).ThenBy(b=>b[0].word).ToList();
    var opts=new System.Threading.Tasks.ParallelOptions {MaxDegreeOfParallelism=6};
    var todo=new HashSet<ulong>(samples.Keys);
    long total=0;int used=0;
    using var output=new StreamWriter(stem+size+".txt");
    // Process a whole unlabelled smaller shape at a time. A target
    // only leaves the queue if every order class has a witness.
    foreach(var B in bundles){
     var D=new Dictionary<ulong,string>[B.Count];
     System.Threading.Tasks.Parallel.For(0,B.Count,opts,i=>{
       D[i]=new QuotientCoverage().generate(size,B[i],todo);
     });
     int count=0;
     foreach(var key in todo.OrderBy(x=>x).ToArray()){
      if(!D.All(index=>index.ContainsKey(key)))continue;
      count++;todo.Remove(key);total+=B.Count;
      output.WriteLine(string.Join(" ",D.Select(index=>index[key])));
     }
     if(count!=0)used++;
     if(todo.Count==0)break;
    }
    Console.WriteLine($"n={size} total={samples.Count} missed={todo.Count} quotients={used} witnesses={total} elapsed={watch.Elapsed}");
    if(todo.Count>0){
     foreach(var k in todo.Take(3))Console.WriteLine($"FAIL [{string.Join(",",samples[k])}]");
     break;
    }
   }
 }
}
