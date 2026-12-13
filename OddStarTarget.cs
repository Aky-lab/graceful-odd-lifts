// PowerShell 7.4+ Add-Type -Path ./OddStarTarget.cs -CompilerOptions '/optimize'
// [OddStarTarget]::Run(16, 18, "$env:TEMP/oddstars")
using System;
using System.Collections.Generic;
using System.Numerics;

public class OddStarTarget {
    const int Cap=30;
    int n;
    int[] adj=new int[Cap];
    static int low(int bits) { return BitOperations.TrailingZeroCount((uint)bits); }

    // Rooted shapes are parent arrays, the root in position zero.
    // List all multisets of smaller rooted shapes as children in descending index order.
    static void attach(int[] p,int start,int[] child){
        p[start]=0;
        for(int i=1;i<child.Length;i++)p[start+i]=start+child[i];
    }
    static void append(int[] p,int start,int limit,List<int[]> list,int[] last,Action<int[]> emit){
        if(p.Length==start){emit(p);return;}
        for(int i=Math.Min(limit,last[Math.Min(p.Length-start,last.Length-1)]);i>=0;i--){
            var t=list[i];
            attach(p,start,t);
            append(p,start+t.Length,i,list,last,emit);
        }
    }
    static List<int[]> rooted(int max,out int[] last){
        var list=new List<int[]>();last=new int[max+1];last[0]=-1;
        for(int k=1;k<=max;k++){
            append(new int[k],1,list.Count-1,list,last,p=>list.Add((int[])p.Clone()));
            last[k]=list.Count-1;
        }
        return list;
    }
    // Callbacks on separate threads receive a temporary parent array.
    public static void Enumerate(int size,Action<int[]> emit){
        if(size<3||size>Cap)throw new ArgumentException();
        var list=rooted(size/2,out int[] last);
        int unique=last[(size-1)/2];
        var opts=new System.Threading.Tasks.ParallelOptions {MaxDegreeOfParallelism=6};
        System.Threading.Tasks.Parallel.For(0,list.Count,opts,i=>{
            int[] p=new int[size];
            if(i<=unique){
                // One centroid. All branches have size strictly below half.
                attach(p,1,list[i]);
                append(p,1+list[i].Length,i,list,last,emit);
            }else{
                // Two centroids. Join the roots of an unordered pair of half-trees.
                Array.Copy(list[i],p,size/2);
                for(int j=unique+1;j<=i;j++){
                    attach(p,size/2,list[j]);emit(p);
                }
            }
        });
    }
    static int pop(int x) {return BitOperations.PopCount((uint)x);}
    static int top(int x) {return BitOperations.Log2((uint)x);}
    int[] parent=new int[Cap], order=new int[Cap], siz=new int[Cap];
    int[] label=new int[Cap], vertex=new int[Cap], forbidden=new int[Cap];
    int[] allowed=new int[2];
    List<(int,int)> covers=new();
    HashSet<int> splits=new();
    int allMask,core,oddCuts,baseOmissions,mu,coreN;
    public long nodes;
    public int K { get; private set; }
    // K=0 for no omission, K=1 when an omission is forced by parity,
    // and K=2 for an omission beyond the structural minimum.
    public int Tests=>splits.Count;

    int matching(int v,int par,out int alt){
       int val=0,d=0;
       for(int m=adj[v]&~(1<<par);m!=0;m&=m-1){
           int c=matching(low(m),v,out int b);
           val+=c;
           d=Math.Max(d,1+b-c);
       }
       alt=val;return val+d;
    }
    void cover(int todo,int cut,int left,int free){
        if(left<0||pop(todo)<left*2)return;
        if(todo==0){
            int k=n%2==0?pop(cut&~oddCuts)%2:0;
            baseOmissions=Math.Min(baseOmissions,k);
            covers.Add((cut,free));
            return;
        }
        int i=low(todo);
        if((adj[i]&~core)!=0)cover(todo^(1<<i),cut,left,free|1<<i);
        if(left>0)for(int w=adj[i]&todo;w!=0;w&=w-1){
            int j=low(w),child=parent[i]==j?i:j;
            cover(todo^(1<<i)^(1<<j),cut|1<<child,left-1,free);
        }
    }

    int place(int i,int x,int open,int avail){
        for(int w=adj[x]&~open;w!=0;w&=w-1){
            int z=1<<Math.Abs(i-label[low(w)]);
            if((avail&z)==0)return -1;
            avail^=z;
        }
        return avail;
    }
    // Optional independent target for searches without an initial parity split.
    Func<int,int[],int[],bool> finalTest;
    bool search(int avail,int open){
        if(avail==0)return finalTest==null||finalTest(n,adj,label);
        nodes++;
        int d=top(avail);
        int rest=avail^(1<<d);
        for(int i=0;i<n-d;i++){
            int j=i+d,u=vertex[i],v=vertex[j];
            if(u>=0&&v>=0)continue;
            int first=u>=0?1<<u:open & allowed[i&1] & (v<0?-1:adj[v]);
            for(;first!=0;first&=first-1){
                int x=low(first);
                if(u<0&&(forbidden[x]&open)!=0)continue;
                int a=u>=0?rest:place(i,x,open|(v<0?0:1<<v),rest);
                if(a<0)continue;
                int second=v>=0?1<<v:open&allowed[j&1]&adj[x];
                vertex[i]=x;label[x]=i;
                for(;second!=0;second&=second-1){
                    int y=low(second);
                    if(v<0&&(forbidden[y]&open)!=0)continue;
                    int b=v>=0?a:place(j,y,open|1<<x,a);
                    if(b<0)continue;
                    vertex[j]=y;label[y]=j;
                    if(search(b,open&~((1<<x)|(1<<y))))return true;
                    if(v<0)vertex[j]=-1;
                }
                if(u<0)vertex[i]=-1;
            }
        }
        return false;
    }

    bool trySplit(int b){
        if(!splits.Add(b))return false;
        allowed[0]=finalTest==null?allMask^b:allMask;
        allowed[1]=finalTest==null?b:allMask;
        for(int t=allMask^core;t!=0;t&=t-1){
            int v=low(t);
            forbidden[v]=adj[low(adj[v])]&~core&allowed[(b>>v)&1]&((1<<v)-1);
        }
        Array.Fill(vertex,-1);
        return search(allMask^1,allMask);
    }
    bool leaves(int todo,int b,int x,int y,int free){
        if(x<0||y<0)return false;
        if(todo==0)return x==0&&y==0&&trySplit(b);
        int i=low(todo);
        int L=adj[i]&~core, count=pop(L);
        int color=(b>>i)&1;
        int need=color==0?x:y;
        int atLeast=(free>>i)&1;
        int chosen=0;
        for(int c=0;c<=Math.Min(need,count);c++){
            if(c>=atLeast&&leaves(todo&(todo-1),b|(color==0?chosen:L^chosen),
                    x-(color==0?c:0),y-(color==0?0:c),free))return true;
            chosen|=(L^chosen)&-(L^chosen);
        }
        return false;
    }
    bool orient(int cut,int free){
        int b=0;
        for(int j=1;j<coreN;j++){
            int v=order[j];
            if((((b>>parent[v])^(cut>>v))&1)!=0)b|=1<<v;
        }
        for(int inv=0;inv<=n%2;inv++){
            int q=inv==0?b:b^core;
            int total=n/2-pop(cut);
            int balance=n/2-pop(q);
            for(int t=q;t!=0;t&=t-1)balance-=pop(adj[low(t)]&~core);
            if(((total^balance)&1)==0&&leaves(core,q,(total+balance)/2,(total-balance)/2,free))return true;
        }
        return false;
    }

    public bool fit(int size,int[] graph){
        n=size;allMask=(1<<n)-1;
        Array.Clear(adj); Array.Copy(graph,adj,n);Array.Clear(forbidden);
        core=0;nodes=0;splits.Clear();covers.Clear();baseOmissions=2;
        for(int i=0;i<n;i++)if(pop(adj[i])>1)core|=1<<i;
        if(core==0)throw new ArgumentException();
        if(finalTest!=null)return trySplit(0);
        coreN=1;order[0]=low(core);parent[order[0]]=-1;
        for(int j=0;j<coreN;j++){
            int v=order[j];
            siz[v]=1+pop(adj[v]&~core);
            for(int m=adj[v]&core&~(1<<parent[v]);m!=0;m&=m-1){
                int u=low(m);
                order[coreN++]=u;
                parent[u]=v;
            }
        }
        oddCuts=0;
        for(int j=coreN-1;j>0;j--){
            int v=order[j];
            siz[parent[v]]+=siz[v];
            if((siz[v]&1)!=0)oddCuts|=1<<v;
        }
        mu=matching(order[0],Cap,out int _);
        cover(core,0,coreN-mu,0);
        K=0;
        if(baseOmissions==0)foreach(var (cut,free) in covers)
            if(orient(cut,free))return true;

        K=baseOmissions==0?2:1;
        foreach(var (cut,free) in covers){
            for(int w=cut;w!=0;w&=w-1)if(orient(cut^(1<<low(w)),free))return true;
            // Allow omitting a pendant partner at one site.
            // If that site has a crossing leaf the previous pass could use it.
            for(int w=free;w!=0;w&=w-1)if(orient(cut,free^(1<<low(w))))return true;
        }
        if(splits.Count==0)throw new Exception("parity obstruction");
        return false;
    }
    string certificate(){
        char[] result=new char[n-1];
        for(int i=0;i<n;i++)for(int s=adj[i];s!=0;s&=s-1){
            int j=low(s);
            if(label[i]>label[j])result[label[i]-label[j]-1]="0123456789abcdefghijklmnopqrstuv"[label[j]];
        }
        if(Array.IndexOf(result,'\0')!=-1)throw new Exception("palette");
        return new String(result);
    }
    int[] tree=new int[Cap];
    public bool fit(int[] p){
        Array.Clear(tree);
        for(int i=1;i<p.Length;i++){
            tree[i]|=1<<p[i];tree[p[i]]|=1<<i;
        }
        return fit(p.Length,tree);
    }
    public static void Run(int start,int stop,string stem){
        RunFiltered(start,stop,stem,null);
    }
    public static void RunFiltered(int start,int stop,string stem,Func<Func<int,int[],int[],bool>> factory){
        if(start<3||stop>Cap)throw new ArgumentException();
        for(int n=start;n<=stop;n++){
           using var output=new System.IO.StreamWriter(stem+n+".txt");
           int fails=0,num=0,corr=0,extra=0;
           long searches=0,steps=0,max=0;
           object mutex=new();
           var time=System.Diagnostics.Stopwatch.StartNew();
           using var pool=new System.Threading.ThreadLocal<OddStarTarget>(
               ()=>new OddStarTarget{finalTest=factory?.Invoke()});
           Enumerate(n,p=>{
              var s=pool.Value;
              bool ok=s.fit(p);
              string word=ok?s.certificate():"";
              lock(mutex){
                  if(ok){
                      output.WriteLine($"{n} {s.K} {word}");
                      if(s.K==1)corr++;
                      if(s.K==2&&++extra<=10)Console.WriteLine($"EXTRA {n} [{string.Join(",",p)}] {word}");
                  }else{
                      if(fails<10)Console.WriteLine($"FAIL {n} [{string.Join(",",p)}]");
                      fails++;
                      output.WriteLine($"FAIL {n} {string.Join(",",p)}");
                  }
                  searches+=s.Tests;steps+=s.nodes;max=Math.Max(max,s.nodes);
                  if(++num%1000000==0)Console.WriteLine($"n={n} {num} after {time.Elapsed}");
              }
           });
           Console.WriteLine($"n={n} total={num} corrected={corr} extra={extra} failures={fails} trials={searches} nodes={steps} max={max} elapsed={time.Elapsed}");
           if(fails>0)break;
        }
    }
}
