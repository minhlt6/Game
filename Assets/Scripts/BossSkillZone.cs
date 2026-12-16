using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Vòng cảnh báo đỏ (Telegraph AoE) của Mini Boss & Final Boss — gắn trên Prefab VFX_BossSkillZone.prefab.
    /// Toàn bộ LineRenderer viền, vòng tròn lấp đầy (TelegraphFill) và Sprite vfx_telegraph_disc.png đều kéo thả trên Prefab.
    /// </summary>
    public sealed class BossSkillZone : MonoBehaviour
    {
        [Header("Thành phần Kéo thả trên Prefab (VFX_BossSkillZone)")]
        [SerializeField] private LineRenderer _ring;
        [SerializeField] private Transform _fillDisc;
        [SerializeField] private SpriteRenderer _fillRenderer;
        [SerializeField] private Sprite _telegraphDiscSprite;

        private EnemyController _owner;
        private float _radius;
        private float _warning;
        private float _age;
        private float _nextTick;
        private bool _fired;
        private Color _tint;
        private string _skillName;

        public static void Spawn(EnemyController boss, Vector2 target, float radius, float warning)
        {
            if (boss == null || boss.Definition == null) return;
            GameObject prefab = GameDatabase.GetBossSkillZonePrefab();
            if (prefab == null) return;

            GameObject obj = Instantiate(prefab, new Vector3(target.x, target.y, 0f), Quaternion.identity);
            obj.name = "BossSkillWarning";
            BossSkillZone zone = obj.GetComponent<BossSkillZone>();
            if (zone != null)
            {
                zone.SetupZone(boss, target, radius, warning);
            }
        }

        private void SetupZone(EnemyController boss, Vector2 target, float radius, float warning)
        {
            _owner = boss;
            _radius = radius;
            _warning = warning;
            _age = 0f;
            _nextTick = 0f;
            _fired = false;

            string id = boss.Definition.Id;
            _skillName = id == "boss_goblin" ? "BẪY TRÓI CHÂN"
                : id == "boss_golem" ? "ĐỊA CHẤN"
                : id == "boss_bone_gargoyle" ? "MƯA XƯƠNG"
                : id == "boss_grim_reaper" ? "LƯỠI HÁI TỬ THẦN"
                : id == "boss_guardian_fire" ? "BIỂN LỬA"
                : "ẤN TỬ VONG";

            _tint = boss.Definition.AppliesBurn
                ? new Color(1f, 0.35f, 0.1f)
                : (boss.Definition.AppliesBleed ? new Color(0.9f, 0.25f, 0.65f) : new Color(1f, 0.75f, 0.2f));

            if (_ring == null) _ring = GetComponent<LineRenderer>();
            if (_ring != null)
            {
                int count = _ring.positionCount > 8 ? _ring.positionCount : 64;
                _ring.positionCount = count;
                for (int i = 0; i < count; i++)
                {
                    float angle = i * Mathf.PI * 2f / count;
                    _ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _radius);
                }
            }

            if (_fillDisc == null)
            {
                Transform t = transform.Find("TelegraphFill");
                if (t != null) _fillDisc = t;
            }
            if (_fillRenderer == null && _fillDisc != null)
            {
                _fillRenderer = _fillDisc.GetComponent<SpriteRenderer>();
            }
            if (_fillDisc != null)
            {
                _fillDisc.localScale = Vector3.one * 0.05f;
            }
            if (_fillRenderer != null)
            {
                if (_fillRenderer.sprite == null && _telegraphDiscSprite != null)
                    _fillRenderer.sprite = _telegraphDiscSprite;
                _fillRenderer.color = new Color(_tint.r, _tint.g, _tint.b, 0.45f);
            }

            FloatingTextPopup.Spawn(target + Vector2.up, _skillName + "!", _tint, 0.14f);
        }

        private void Update()
        {
            GrindAndGloryManager manager = GrindAndGloryManager.Instance;
            if (_owner == null || _owner.IsDead || manager == null ||
                (manager.State != GameFlowState.Playing && manager.State != GameFlowState.Paused && manager.State != GameFlowState.LevelUpSelection))
            {
                Destroy(gameObject);
                return;
            }
            if (!manager.IsGameplayActive) return;

            _age += Time.deltaTime;
            float progress = Mathf.Clamp01(_age / Mathf.Max(0.05f, _warning));
            if (_ring != null)
            {
                Color ringCol = new Color(_tint.r, _tint.g, _tint.b, _age < _warning ? 0.55f + 0.45f * Mathf.PingPong(_age * 5f, 1f) : 1f);
                _ring.startColor = ringCol;
                _ring.endColor = ringCol;
            }

            if (_fillDisc != null && _fillRenderer != null)
            {
                if (_age < _warning)
                {
                    float curRadius = Mathf.Lerp(0.08f, _radius, progress);
                    _fillDisc.localScale = new Vector3(curRadius, curRadius, 1f);
                    _fillRenderer.color = new Color(_tint.r, _tint.g, _tint.b, Mathf.Lerp(0.32f, 0.78f, progress));
                }
                else
                {
                    _fillDisc.localScale = new Vector3(_radius, _radius, 1f);
                    _fillRenderer.color = new Color(_tint.r, _tint.g, _tint.b, 0.42f);
                }
            }

            if (_age < _warning) return;

            bool fire = _owner.Definition.AppliesBurn;
            bool bleed = _owner.Definition.AppliesBleed;
            if (!_fired || (fire && _age >= _nextTick))
            {
                bool firstImpact = !_fired;
                _fired = true;
                _nextTick = _age + 0.85f;
                if (firstImpact)
                {
                    manager.TriggerCameraShake(0.28f, 0.25f);
                }
                PlayerController player = PlayerController.Instance;
                if (player != null && !player.IsDead && Vector2.Distance(transform.position, player.transform.position) <= _radius + 0.3f)
                {
                    if (!fire && !bleed) player.ApplyBossSlow(1.5f);
                    float mult = fire
                        ? (_owner.Definition.Category == MonsterCategory.FinalBoss ? 0.95f : 0.85f)
                        : (_owner.Definition.Category == MonsterCategory.FinalBoss ? (bleed ? 1.45f : 1.40f) : 1.30f);
                    player.TakeDamageFromMonster(_owner.EffectiveStrength * mult, _skillName, fire, bleed);
                }
                CombatAoEEffect.SpawnImpactBurst(transform.position, "Sprites/fx_boss_aoe", _tint, _radius);
            }
            if (_age >= _warning + (fire ? 2.6f : 0.3f)) Destroy(gameObject);
        }
    }
}
