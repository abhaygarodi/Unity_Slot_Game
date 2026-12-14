using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Fountain of spinning coins for big wins and the jackpot, built from pooled UI images
    /// (a particle system would render behind a screen-space overlay canvas).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class CoinShower : MonoBehaviour
    {
        private sealed class Coin
        {
            public RectTransform Rect;
            public Vector2 Velocity;
            public float AngularVelocity;
            public float FlipSpeed;
            public float Age;
        }

        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Vector2 sizeRange = new Vector2(38f, 70f);
        [SerializeField] private Vector2 launchSpeedRange = new Vector2(1100f, 1750f);
        [Tooltip("Spread around straight up, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float spreadAngle = 38f;
        [SerializeField] private float gravity = 2200f;
        [Tooltip("Launch point relative to the centre of this rect.")]
        [SerializeField] private Vector2 launchOffset = new Vector2(0f, -250f);

        private readonly List<Coin> _activeCoins = new List<Coin>();
        private readonly Stack<Coin> _pool = new Stack<Coin>();
        private RectTransform _area;

        private void Awake()
        {
            _area = (RectTransform)transform;
        }

        public void Burst(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Launch(GetCoin());
            }
        }

        private void Update()
        {
            if (_activeCoins.Count == 0)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;
            float floor = -_area.rect.height * 0.5f - 100f;

            // Iterate backwards so finished coins can be removed in place.
            for (int i = _activeCoins.Count - 1; i >= 0; i--)
            {
                Coin coin = _activeCoins[i];
                coin.Age += deltaTime;
                coin.Velocity.y -= gravity * deltaTime;
                coin.Rect.anchoredPosition += coin.Velocity * deltaTime;
                coin.Rect.localRotation = Quaternion.Euler(0f, 0f, coin.Rect.localEulerAngles.z + coin.AngularVelocity * deltaTime);

                // Squash horizontally on a cosine to fake the coin flipping in 3D.
                float flip = Mathf.Cos(coin.Age * coin.FlipSpeed);
                coin.Rect.localScale = new Vector3(Mathf.Max(0.15f, Mathf.Abs(flip)), 1f, 1f);

                if (coin.Rect.anchoredPosition.y < floor && coin.Velocity.y < 0f)
                {
                    coin.Rect.gameObject.SetActive(false);
                    _activeCoins.RemoveAt(i);
                    _pool.Push(coin);
                }
            }
        }

        private Coin GetCoin()
        {
            if (_pool.Count > 0)
            {
                return _pool.Pop();
            }

            var coinObject = new GameObject("Coin", typeof(RectTransform), typeof(Image));
            coinObject.transform.SetParent(transform, false);
            var image = coinObject.GetComponent<Image>();
            image.sprite = coinSprite;
            image.raycastTarget = false;
            return new Coin { Rect = (RectTransform)coinObject.transform };
        }

        private void Launch(Coin coin)
        {
            // Cosmetic randomness only, so UnityEngine.Random is fine here; game outcomes
            // always come from the secure RNG in the model.
            float size = Random.Range(sizeRange.x, sizeRange.y);
            float angle = (90f + Random.Range(-spreadAngle, spreadAngle)) * Mathf.Deg2Rad;
            float speed = Random.Range(launchSpeedRange.x, launchSpeedRange.y);

            coin.Rect.sizeDelta = new Vector2(size, size);
            coin.Rect.anchoredPosition = launchOffset + new Vector2(Random.Range(-60f, 60f), 0f);
            coin.Rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            coin.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            coin.AngularVelocity = Random.Range(-360f, 360f);
            coin.FlipSpeed = Random.Range(6f, 14f);
            coin.Age = 0f;
            coin.Rect.gameObject.SetActive(true);
            coin.Rect.SetAsLastSibling();
            _activeCoins.Add(coin);
        }
    }
}
