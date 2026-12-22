using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    // Match the workshop's Resources-based lettering. Step copy stays with
    // the existing fold recipe. User text is always supplied after lookup.
    [System.Serializable]
    sealed class WorkshopText
    {
        public static WorkshopText Load() =>
            JsonUtility.FromJson<WorkshopText>(Resources.Load<TextAsset>("WorkshopRussian").text);

        public string medal=null;
        public string greeting=null;
        public string claim=null;
        public string earned=null;
        public string claimFailed=null;
        public string workshop=null;
        public string finished=null;
        public string pickUp=null;
        public string save=null;
        public string helpTitle=null;
        public string dismissHelp=null;
        public string[] pull=null;
        public string[] help=null;
        public static readonly string[] TurtleHelp={
            "Тяни красную бусину к колечку. Пробел выполнит шаг.",
            "Правая кнопка вращает, колесо приближает. R вернёт вид.",
            "F перевернёт лист. Backspace отменит последний шаг.",
            "Возьми инструмент и рисуй с зажатой левой кнопкой.",
            "Esc вернёт инструмент. Ctrl+Z отменит правку.",
            "Двойной щелчок по столу вернёт фигурку к тебе.",
            "Перетащи наклейку на лист. Снять её можно в «Украшениях».",
            "Сохрани фигурку. Открой «Мои оригами», чтобы её изменить."
        };
        public string chooseTemplate=null;
        public string chooseFrog=null;
        public string applyColor=null;
        public string chooseColor=null;
        public string restart=null;
        public string stickerFree=null;
        public string decorate=null;
        public string returnTool=null;
        public string thickness=null;
        public string palette=null;
        public string zoomOut=null;
        public string marker=null;
        public string pencil=null;
        public string eraser=null;
        public string flip=null;
        public string flipBack=null;
        public string flipAgain=null;
        public string eyes=null;
        public string mouth=null;
        public string openSupplies=null;
        public string openPaper=null;
        public string paper=null;
        public string openStickers=null;
        public string scrollSticker=null;
        public string placeSticker=null;
        public string wrongWay=null;
        public string dropSticker=null;
        public string drawMarker=null;
        public string drawPencil=null;
        public string rub=null;
        public string jump=null;
    }
}
