using UnityEngine;

namespace Rupu.Act3
{
    /// <summary>第三幕的轻量攻击单位：普通倭寇 3 下，Boss 多段血。</summary>
    public class Act3Enemy : MonoBehaviour
    {
        public Act3Director director;
        public Act3Player player;
        public int hp = 3;
        public int maxHp = 3;
        public bool dead;
        public bool boss;
        public string displayName = "";
        public float speed = 1.35f;
        public float attackRange = 1.9f;
        public float attackDamage = 8f;
        public bool holdPosition;

        private Animator animator;
        private float nextAttackAt;
        private bool configured;
        private string idleState = "EN_SwordIdleLoop";
        private string attackState = "EN_SwordAttack1";
        private string hitState = "EN_SwordHit";
        private string deathState = "EN_SwordDeath";

        public bool IsBoss { get { return boss; } }
        public bool IsAlive { get { return !dead && gameObject.activeSelf; } }
        public float Health01 { get { return maxHp > 0 ? Mathf.Clamp01((float)hp / maxHp) : 0f; } }

        public void Configure(Act3Director d, Act3Player p)
        {
            Configure(d, p, 3, false, "", 1.35f, 8f);
        }

        public void Configure(Act3Director d, Act3Player p, int hitPoints, bool isBoss, string name,
            float moveSpeed, float damage)
        {
            director = d;
            player = p;
            hp = Mathf.Max(1, hitPoints);
            maxHp = hp;
            boss = isBoss;
            displayName = name;
            speed = moveSpeed;
            attackDamage = damage;
            configured = true;
            dead = false;
            holdPosition = false;
            nextAttackAt = Time.time + 0.9f;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (boss)
            {
                idleState = "";
                attackState = "";
                hitState = "";
                deathState = "";
            }
            Play(idleState, 99f);
        }

        public void Place(Vector3 position, float yaw)
        {
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            // 贴地：墙顶/地面都有碰撞，避免敌人被摆到半空。
            RaycastHit hit;
            if (Physics.Raycast(position + Vector3.up * 4f, Vector3.down, out hit, 12f, ~0, QueryTriggerInteraction.Ignore))
                transform.position = new Vector3(position.x, hit.point.y + 0.02f, position.z);
        }

        private void Update()
        {
            if (!configured || dead || director == null || player == null) return;
            if (!director.InCombat) return;
            if (holdPosition) return;
            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 260f * Time.deltaTime);
            if (dist > attackRange)
                transform.position += to.normalized * speed * Time.deltaTime;
            else if (Time.time >= nextAttackAt)
            {
                nextAttackAt = Time.time + (boss ? 1.6f : 1.9f);
                Play(attackState, 1f);
                director.DamagePlayer(attackDamage);
            }
        }

        public void TakeHit()
        {
            TakeHit(1);
        }

        public void TakeHit(int damage)
        {
            if (dead) return;
            hp -= Mathf.Max(1, damage);
            if (hp <= 0)
            {
                dead = true;
                Play(deathState, 1.4f);
                if (director != null) director.EnemyKilled(this);
                Invoke("HideBody", 1.6f);
            }
            else
            {
                Play(hitState, 0.4f);
            }
        }

        /// <summary>火炮直接击杀：不走 EnemyKilled，避免和炮战阶段结算冲突。</summary>
        public void CannonKill()
        {
            if (dead) return;
            dead = true;
            Play(deathState, 0.8f);
            Invoke("HideBody", 0.6f);
        }

        private void HideBody()
        {
            gameObject.SetActive(false);
        }

        private void Play(string state, float seconds)
        {
            if (string.IsNullOrEmpty(state)) return;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.CrossFade(state, 0.1f);
        }
    }
}
