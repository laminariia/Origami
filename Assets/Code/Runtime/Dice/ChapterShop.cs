using System.Linq;
using Origami.Core.Dice;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        const float CheckoutTime = 1.15f;
        readonly Card[] shelf = new Card[2];
        GameObject shop;
        Transform yara, wave, eyes;
        Quaternion restHead, restWing;
        float checkout;
        int purchase;
        bool ShowingShop => !title && (run?.page == Page.Market || (run?.page == Page.Map && checkout > 0));

        bool ShopPick(int choice)
        {
            if (!ShowingShop || pause || manual || settings) return false;
            if (checkout > 0)
            {
                if (choice == 2) checkout = 0;
                return false;
            }
            if (choice == 2)
            {
                if (!run.Take(choice)) return false;
                Sound(Cue.Page);
                return true;
            }

            // Offer uses the current page. Take moves to the map before the card starts flying.
            for (int i = 0; i < shelf.Length; i++) shelf[i] = Book.Get(run.Offer(i));
            if (!run.Take(choice)) return false;
            purchase = choice;
            checkout = CheckoutTime;
            Sound(Cue.Buy);
            return true;
        }

        bool ShopKeys(Keyboard k)
        {
            if (k == null || pause || manual || settings) return false;
            if (k.leftArrowKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) Cycle(-1);
            else if (k.rightArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame) Cycle(1);
            else if (k.enterKey.wasPressedThisFrame && padSpot >= 0 && padSpot < spots.Count)
                Dispatch(spots[padSpot]);
            else if (k.digit1Key.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame)
            {
                if (checkout == 0 && run.coins >= Journey.ShopPrice)
                    Dispatch(new Spot(default, Cmd.Pick, k.digit1Key.wasPressedThisFrame ? 0 : 1));
            }
            else return false;
            return true;
        }

        void UpdateShop()
        {
            if (!pause && !manual && !settings && checkout > 0)
            {
                const float touch = CheckoutTime - .75f;
                float previous = checkout;
                checkout = Mathf.Max(0, checkout - FrameStep);
                if (previous > touch && checkout <= touch) Sound(Cue.Drop);
            }
            if (!ShowingShop)
            {
                checkout = 0;
                if (shop && shop.activeSelf) shop.SetActive(false);
                return;
            }

            SetStage(false);
            if (!shop)
            {
                shop = Instantiate(Resources.Load<GameObject>("City/Shop/Stationery"), transform);
                ApplyCityPaper(shop);
                yara = shop.transform.Find("Yara");
                wave = shop.transform.Find("Wave");
                eyes = shop.transform.Find("Eyes");
                eyes.SetParent(yara, true);
                var light = new MaterialPropertyBlock();
                light.SetFloat("_Lift", .84f);
                shop.transform.Find("Lanterns").GetComponent<Renderer>().SetPropertyBlock(light);
                restHead = yara.localRotation;
                restWing = wave.localRotation;
                var sun = new GameObject("Витрина").AddComponent<Light>();
                sun.transform.SetParent(shop.transform, false);
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(38, 149, 0);
                sun.shadows = LightShadows.Soft;
                sun.color = new Color(1f, .9f, .77f);
                sun.intensity = 1.12f;
                sun.shadowStrength = .78f;
                sun.shadowNormalBias = .12f;
            }
            if (!shop.activeSelf) shop.SetActive(true);
            lens.ResetProjectionMatrix();
            lens.orthographic = true;
            lens.orthographicSize = Screen.height / Scale * .005f;
            lens.transform.SetPositionAndRotation(new Vector3(0, 6.075f, 18), Quaternion.Euler(5, 180, 0));
            float beat = Mathf.Sin(checkout / CheckoutTime * Mathf.PI);
            float tilt = -3f + 1.3f * Mathf.Sin(ViewTime * 1.9f);
            yara.localRotation = Quaternion.Euler(beat * 11, 0, tilt + beat * 9) * restHead;
            wave.localRotation = Quaternion.Euler(0, 0, 12 + beat * 45) * restWing;
            float blink = Mathf.Abs(Mathf.Repeat(ViewTime, 3.8f) - 2.2f);
            eyes.localScale = new Vector3(1, Mathf.SmoothStep(.11f, 1, blink / .095f), 1);
        }

        static Rect ShopCard(int slot, Card card)
        {
            float height = card.Size == 2 ? 346 : 244;
            return new Rect(52 + slot * 432, 549 - height, 394, height);
        }

        void DrawStickerShelf(bool enough)
        {
            var shelfBox=new Rect(945,488,446,277);
            Comic.Paint(Offset(shelfBox,8,7),Comic.Mark.Sheet,Comic.Pink);
            Panel(shelfBox,Cream);
            Headline(new Rect(964,468,386,64),"Наклейки",30,Gold);
            for(int i=0;i<3;i++)
            {
                var item=(Sticker)(1<<i);
                bool owned=(run.collected&item)!=0;
                var r=new Rect(962+140*i,547,130,193);
                bool hot=r.Contains(pointer);
                bool buy=enough&&!owned;
                if(buy)Add(r,Cmd.BuySticker,(int)item);
                float age=hoverFX.Age(r,hot);
                var matrix=GUI.matrix;
                if(hot)Comic.Turn(r.center,-2,Comic.Pop(age+.058f)*1.045f);
                Comic.Plate(r,hot?Gold:owned?Pale:Ink,2);
                Comic.Paint(Grow(r,-4),Comic.Mark.Halftone,Fade(hot?Ink:Cream,.19f));
                var center=new Vector2(r.center.x,r.y+69);
                if(hot)Comic.Paint(new Rect(r.x+1,r.y+9,128,119),Comic.Mark.Burst,Comic.Pink);
                Comic.StickerBadge(center,item,hot?56:49);
                var price=new Rect(r.x+12,r.yMax-61,106,49);
                Comic.Plate(price,owned?Comic.Mint:buy?Cream:Pale,2);
                if(owned)
                {
                    var p=price.center;
                    Line(p+new Vector2(-14,0),p+new Vector2(-5,9),6,Ink);
                    Line(p+new Vector2(-5,9),p+new Vector2(15,-9),6,Ink);
                }
                else Money(new Rect(price.x+15,price.y,74,price.height),Journey.ShopPrice,enough?Ink:Red);
                GUI.matrix=matrix;
                if(!hot)continue;
                Comic.Plate(new Rect(929,297,472,153),Ink,3,Comic.Mark.Sheet);
                Label(new Rect(945,307,440,40),PaperRules.Name(item),24,Gold,display);
                Label(new Rect(947,347,436,62),PaperRules.Description(item),18,Cream,strong);
                Label(new Rect(947,410,436,30),owned?"Уже в коллекции":"Место на бумаге   "+PaperRules.Cost(item)+" / "+PaperRules.Capacity,17,Comic.Mint,strong);
            }
        }

        void DrawShop()
        {
            bool bought = checkout > 0, enough = run.coins >= Journey.ShopPrice;
            string hello = bought ? "Уложила в рюкзак. В добрый путь!" :
                enough ? "Одна покупка за визит. Что возьмёшь?" : "Пока можешь приглядеться.";
            var speech = new Rect(52, 40, 826, 126);
            Panel(speech, Ink);
            var speechMatrix=GUI.matrix;
            Comic.Turn(new Vector2(888,124),-91);
            Comic.Paint(new Rect(863,79,51,84),Comic.Mark.Tail,Ink);
            GUI.matrix=speechMatrix;
            Fibres(speech);
            Label(new Rect(82, 50, 730, 46), "Яра  ·  Лавка у моста", 28, Gold, display, TextAnchor.MiddleLeft);
            Label(new Rect(82, 93, 778, 56), hello, 23, Cream, strong, TextAnchor.MiddleLeft);

            for (int i = 0; i < 2; i++)
            {
                var card = bought ? shelf[i] : Book.Get(run.Offer(i));
                var r = ShopCard(i, card);
                if (bought && purchase == i) continue;
                bool available = enough && !bought;
                var buy = new Rect(r.x, 625, r.width, 68);
                bool hover = available && buy.Contains(pointer);
                bool down = hover && pressed.cmd == Cmd.Pick && pressed.id == i;
                var before=GUI.matrix;
                if(hover)Comic.Turn(r.center,i==0?-1.5f:1.5f,1.025f);
                Comic.Paint(Grow(r,6),Comic.Mark.Sheet,hover?Gold:Cream);
                CardFace(r,card);
                GUI.matrix=before;
                var strip = new Rect(r.x, 561, r.width, 44);
                Panel(strip, Cream, 7);
                string need = card.Cost == 0 ? "Без кубика" :
                    card.Cost == 2 ? "Два кубика · " + card.Rule :
                    card.Need == Need.Any && card.Charge == 0 ? "Любой кубик" :
                    card.Need == Need.Odd ? "Нечётный кубик" :
                    card.Need == Need.Even ? "Чётный кубик" : "Кубик · " + card.Rule;
                Label(strip, need + (card.Size == 2 ? "    /    2 места" : "    /    1 место"), 20, Ink, strong);
                if (bought) continue;
                if (available) Add(buy, Cmd.Pick, i);
                buy=hoverFX.Button(buy,available,true,hover,down);
                Label(new Rect(buy.x + 59, buy.y, 160, buy.height), "Купить", 27, available?Ink:Slate, strong);
                Money(new Rect(buy.x+230,buy.y,88,buy.height),Journey.ShopPrice,available?Ink:Slate,26);
            }
            if(run.tabletop&&!bought) DrawStickerShelf(enough);
            if(bought || !enough)
            {
                var balance = new Rect(52, 720, 826, 52);
                Panel(balance, Ink, 8);
                if(bought)Label(balance,"В рюкзаке  ·  "+shelf[purchase].Name,23,Cream,strong);
                else
                {
                    Label(new Rect(306,720,192,52),"Не хватает",22,Cream,strong);
                    Money(new Rect(511,720,78,52),Journey.ShopPrice-run.coins,Gold);
                }
            }

            float left = -Margin.x / Scale;
            Box(new Rect(left, 798, Screen.width / Scale, Screen.height / Scale), Ink);
            Box(new Rect(left, 798, Screen.width / Scale, 4), Gold);
            Wallet(179,821);
            Label(new Rect(310, 819, 464, 64), "Бой " + (run.stage + 1) + " из " + (Journey.Last + 1), 22, Cream, strong);
            var pack = new Rect(785, 819, 220, 64);
            float arrived = Mathf.Clamp01((CheckoutTime - checkout) / .86f);
            float bounce = bought && arrived >= 1 ? Mathf.Sin(Mathf.PI * checkout / (CheckoutTime - .86f)) : 0;
            Panel(Grow(pack, 6 * bounce), bought ? Gold : Fade(Cream, .12f), 8);
            var thread = bought ? Ink : Cream;
            float x = pack.x + 29, y = pack.center.y;
            Box(new Rect(x + 5, y - 21, 17, 15), thread, 5);
            Box(new Rect(x + 8, y - 18, 11, 12), bought ? Gold : Ink, 3);
            Box(new Rect(x - 2, y - 14, 31, 32), thread, 6);
            Box(new Rect(x + 2, y + 3, 23, 3), bought ? Gold : Ink);
            Label(new Rect(pack.x + 63, pack.y, 143, pack.height), "Рюкзак   " + run.Backpack().Count(), 21, thread, strong);
            Button(new Rect(1035, 819, 146, 64), "Пауза", Cmd.Pause, size: 20);
            Button(new Rect(1204, 819, 184, 64), "Выйти", Cmd.Pick, 2, size: 23);
            if (bought)
            {
                float t = Mathf.SmoothStep(0, 1, arrived);
                if (t >= 1) return;
                var face = ShopCard(purchase, shelf[purchase]);
                face.center = Vector2.Lerp(face.center, new Vector2(x + 14, y), t) + Vector2.down * (145 * Mathf.Sin(t * Mathf.PI));
                var matrix = GUI.matrix;
                Pivot(face.center, t * 19, 1 - t * .95f);
                CardFace(face, shelf[purchase]);
                GUI.matrix = matrix;
            }
        }
    }
}
