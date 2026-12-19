using UnityEngine.SceneManagement;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        public void OpenAstraMain()
        {
            if (!Finished || leaving) return;
            leaving = true;
            SceneManager.LoadScene("AstraMain");
        }
    }
}
