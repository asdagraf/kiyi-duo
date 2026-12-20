using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static AshesOfOrder.IsoMath;
using static AshesOfOrder.PixelCanvas;

namespace AshesOfOrder;

internal sealed class CountyView(County w) : IDisposable
{
    private const int Side=Chunk.Side, Width=Side*32;
    private const float Scale=2*T/48;
    private readonly Dictionary<(Land,Stripe,int),uint[]> tiles=new();
    private readonly Dictionary<int,ImageTexture> terrain=new();
    private readonly Queue<int> age=new();
    private readonly Dictionary<(int,int,bool),Stamp> sprites=new();
    private readonly List<(Stamp Sprite,Rect2 Bounds,bool Fade)> visible=new();
    private readonly record struct Stamp(ImageTexture Texture,Vector2 Anchor,Vector2 Size);
    public int ChunkCount {get;private set;}
    public ImageTexture Map {get;} = Overview(w);

    public void Dispose()
    {
        Map.Dispose();
        foreach(var s in sprites.Values) s.Texture.Dispose();
        foreach(var t in terrain.Values) t.Dispose();
    }

    private static uint Rgba(int rgb) => 0xff000000u | (uint)((rgb&255)<<16 | (rgb&65280) | rgb>>16);
    private static ImageTexture Texture(byte[] data,int width,int height)
    {
        using var image=Image.CreateFromData(width,height,false,Image.Format.Rgba8,data);
        return ImageTexture.CreateFromImage(image);
    }
    private static ImageTexture Overview(County w)
    {
        var data=new byte[w.Tiles.Length*4];
        var pix=MemoryMarshal.Cast<byte,uint>(data.AsSpan());
        for(int i=0;i<w.Tiles.Length;i++)
            pix[i]=Rgba(w.Tiles[i] switch
            {
                Land.Woods=>0x385645,Land.Crops=>0x88864f,Land.Wheat=>0xad985c,Land.Water=>0x437287,
                Land.Gravel=>0xb89978,Land.Road or Land.Bridge=>0xd5c9a3,Land.Pavement or Land.Parking=>0x626362,
                Land.Runway=>0x343938,Land.Lawn=>0x809169,_=>0x77834e
            });
        foreach(var b in w.Buildings)
        for(int x=b.Lot.Position.X;x<b.Lot.End.X;x++)
        for(int y=b.Lot.Position.Y;y<b.Lot.End.Y;y++) pix[w.Index(x,y)]=Rgba(0x553f37);
        return Texture(data,w.Size,w.Size);
    }

    // 32x16 rhombus, packed scanlines. Top/bottom halves meet on half-pixel centres.
    private uint[] Tile(Land tile,Stripe mark,int v)
    {
        if(tiles.TryGetValue((tile,mark,v),out var result)) return result;
        int color=tile switch
        {
            Land.Woods=>0x617043,Land.Lawn=>0x858b56,Land.Crops=>0x878442,Land.Wheat=>0xba9959,
            Land.Pavement=>0xa69f8c,Land.Parking=>0x74746b,Land.Road=>0x585954,Land.Bridge=>0x696865,
            Land.Gravel=>0xaa8c63,Land.Water=>0x47777b,Land.Bank=>0x978457,Land.Runway=>0x41474a,_=>0x969154
        };
        result=new uint[256];
        int index=0;
        var rng=new Random(v*73+13);
        for(int y=0;y<16;y++)
        {
            int r=2*Math.Min(y,15-y)+1;
            for(int x=-r;x<r;x++)
            {
                int a=(2*y+x+1)/2,b=(2*y-x)/2;
                int value=Tint(color,rng.Next(-10,10)+v%8-4);
                switch(tile)
                {
                    case Land.Water:
                        value=Tint(color,rng.Next(-4,5)+((y+v)%8==0 && Math.Abs(x)<6 ? 21:0)); break;
                    case Land.Crops: case Land.Wheat:
                        value=Tint(value,(b%4) switch {0=>-36,1=>-8,2=>17,_=>6}); break;
                    case Land.Pavement:
                        if(a%8==0 || b%8==0) value=Tint(value,-21);
                        else if(a%8==1 || b%8==1) value=Tint(value,10);
                        break;
                    case Land.Parking:
                        if(a==0 && b<13) value=0xc3bda0; break;
                    case Land.Gravel:
                        if(b%9<3) value=Tint(value,-9); break;
                    case Land.Road: case Land.Bridge: case Land.Runway:
                        if(v==1 && Math.Abs(a-b/2-3-Math.Sin(b*1.3))<.7) value=0x373936;
                        if(mark is Stripe.CrossingX or Stripe.CrossingY)
                        {
                            int u=mark==Stripe.CrossingX?a:b;
                            if(u>2 && u<13 && (mark==Stripe.CrossingX?b:a)%4<2) value=0xcac5a9;
                        }
                        else if(mark!=Stripe.None)
                        {
                            int u=mark==Stripe.Across?b:a;
                            if(u==6 || u==9) value=tile==Land.Runway?0xddd7bc:0xba984c;
                        }
                        break;
                    default:
                        if(rng.Next(35)==0) value=Tint(value,23); break;
                }
                result[index++]=Rgba(value);
            }
        }
        tiles[(tile,mark,v)]=result;
        return result;
    }
    private ImageTexture Ground(int id,int x0,int y0)
    {
        if(terrain.TryGetValue(id,out var texture)) return texture;
        var data=new byte[Width*Width*2];
        var pixels=MemoryMarshal.Cast<byte,uint>(data.AsSpan());
        for(int y=0;y<Side;y++)
        for(int x=0;x<Side;x++)
        {
            int i=w.Index(x0+x,y0+y);
            var t=Tile(w.Tiles[i],w.Marks[i],(int)(CountyGenerator.Hash(x+x0,y+y0,w.Seed)%16));
            int j=0;
            for(int k=0;k<16;k++)
            {
                int r=2*Math.Min(k,15-k)+1;
                int dst=Width/2+(x-y)*16-r+((x+y)*8+k)*Width;
                t.AsSpan(j,2*r).CopyTo(pixels.Slice(dst,2*r));
                j+=2*r;
            }
        }
        if(age.Count>=64)
        {
            int old=age.Dequeue();
            terrain[old].Dispose();
            terrain.Remove(old);
        }
        texture=Texture(data,Width,Width/2);
        terrain[id]=texture;
        age.Enqueue(id);
        return texture;
    }
    private Stamp Sprite(int kind,int v,bool mirror)
    {
        if(sprites.TryGetValue((kind,v,mirror),out var s)) return s;
        var art=kind<100?Scenery.Draw((Prop)kind,v,mirror):Buildings.Draw((House)(kind-100),v,mirror);
        var tex=art.Texture();
        var stamp=new Stamp(tex,art.Offset*Scale,tex.GetSize()*Scale);
        sprites[(kind,v,mirror)]=stamp;
        return stamp;
    }
    public void Prepare(CanvasItem canvas,Battle game,Rect2 view,List<(float,int,int)> order)
    {
        visible.Clear();
        ChunkCount=0;
        var center=CanvasToWorld(view.GetCenter())/T;
        float extent=(view.Size.X*.25f+view.Size.Y*.5f)/T+15;
        var near=view.Grow(500);
        void Place(Stamp sprite,Vector2 point,float depth,bool solid)
        {
            var rect=new Rect2(point-sprite.Anchor,sprite.Size);
            if(!rect.Intersects(view)) return;
            bool Behind(Vector2 pos) => depth>Depth(pos) && rect.HasPoint(Iso(pos)-new Vector2(0,12));
            bool fade=false;
            if(solid)
            {
                fade=Behind(game.Heal.Position);
                foreach(var s in game.Soldiers) fade|=Behind(s.Position);
            }
            order.Add((depth,5,visible.Count));
            visible.Add((sprite,rect,fade));
        }
        for(int cy=Math.Max(0,(int)(center.Y-extent)/Side);cy<w.Columns && cy*Side<=center.Y+extent;cy++)
        for(int cx=Math.Max(0,(int)(center.X-extent)/Side);cx<w.Columns && cx*Side<=center.X+extent;cx++)
        {
            int x=cx*Side,y=cy*Side,id=cy*w.Columns+cx;
            var origin=Iso(x*T,y*T);
            float radius=Side*T;
            var bounds=new Rect2(origin-new Vector2(radius,0),new Vector2(radius*2,radius));
            if(!bounds.Intersects(near)) continue;
            Vector2 d=(bounds.GetCenter()-view.GetCenter()).Abs()-view.Size*.5f;
            float separation=Math.Max(0,d.X)+2*Math.Max(0,d.Y)-radius;
            if(separation>1200) continue;
            if(separation<=2)
            {
                canvas.DrawTextureRect(Ground(id,x,y),bounds,false);
                ChunkCount++;
            }
            var chunk=w.Chunks[id];
            foreach(int index in chunk.Buildings)
            {
                var b=w.Buildings[index];
                var front=(Vector2)b.Lot.End*T;
                if(!near.HasPoint(Iso(front))) continue;
                Place(Sprite(100+(int)b.Type,b.Variant,b.Mirror),Iso(front)-new Vector2(0,12),Depth(front)-.5f,true);
            }
            foreach(var p in chunk.Props)
            {
                var pos=CellCenter(p.Cell);
                var screen=Iso(pos);
                if(screen.X<view.Position.X-130 || screen.X>view.End.X+130 || screen.Y<view.Position.Y-32 || screen.Y>view.End.Y+245) continue;
                Place(Sprite((int)p.Kind,p.Variant,p.Mirror),screen,Depth(pos),p.Kind is Prop.Pine or Prop.Oak);
            }
        }
    }
    public void Draw(CanvasItem canvas,int index)
    {
        var s=visible[index];
        canvas.DrawTextureRect(s.Sprite.Texture,s.Bounds,false,s.Fade?new Color(1,1,1,.44f):Colors.White);
    }
}
