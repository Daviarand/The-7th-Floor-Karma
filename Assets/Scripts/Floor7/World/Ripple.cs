using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Lingkaran tipis yang melebar lalu hilang, sebagai gambaran bunyi yang merambat.</summary>
    [RequireComponent(typeof(Renderer))]
    public class Ripple : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public float size = 5f;
        public float seconds = 0.9f;

        Renderer view;
        MaterialPropertyBlock block;
        Color color;
        float age;

        void Awake()
        {
            view = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            color = view.sharedMaterial.GetColor(BaseColor);
            Apply();
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= seconds) Destroy(gameObject);
            else Apply();
        }

        void Apply()
        {
            float t = age / seconds;
            transform.localScale = Vector3.one * Mathf.Lerp(0.2f, size, 1f - (1f - t) * (1f - t));
            block.SetColor(BaseColor, new Color(color.r, color.g, color.b, color.a * (1f - t)));
            view.SetPropertyBlock(block);
        }
    }
}
