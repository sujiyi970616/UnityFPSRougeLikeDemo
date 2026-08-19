using UnityEngine;

namespace FPSRougeLike.Framework.AssetPipeline
{
    /// <summary>
    /// 代码生成资产提供者 —— 用 Primitive 几何体构建默认视觉表现。
    /// 将当前 BuildSafeMaterial + CreatePrimitive 逻辑封装于此。
    /// 当美术资产不可用时作为回退。
    /// </summary>
    public class CodeGenAssetProvider : IAssetProvider
    {
        // CodeGenAssetProvider 永远不认为自己有"真实资产"
        public bool HasAsset(string assetId) => false;

        public GameObject GetEnemyPrefab(string enemyId)
        {
            return enemyId switch
            {
                "boss" => BuildBossEnemy(),
                _ => BuildDefaultEnemy(enemyId),
            };
        }

        public GameObject GetWeaponModel(string weaponId)
        {
            return weaponId switch
            {
                "pistol" => BuildWeaponModel(new Color(0.3f, 0.3f, 0.35f)),
                "rifle" => BuildWeaponModel(new Color(0.2f, 0.2f, 0.25f)),
                "shotgun" => BuildWeaponModel(new Color(0.25f, 0.2f, 0.15f)),
                _ => BuildWeaponModel(new Color(0.2f, 0.2f, 0.25f)),
            };
        }

        public GameObject GetEffect(string effectId)
        {
            return effectId switch
            {
                "hit_enemy" => BuildHitEffect(new Color(1f, 0.2f, 0.1f)),
                "hit_world" => BuildHitEffect(new Color(1f, 0.8f, 0.2f)),
                "muzzle_flash" => BuildMuzzleFlash(),
                _ => BuildHitEffect(Color.white),
            };
        }

        public Material GetMaterial(string materialId)
        {
            return materialId switch
            {
                "floor" => MakeLit(new Color(0.38f, 0.35f, 0.32f)),
                "wall" => MakeLit(new Color(0.25f, 0.22f, 0.2f)),
                "portal" => MakeLit(new Color(0f, 1f, 0.2f)),
                "enemy_default" => MakeLit(new Color(1f, 0.15f, 0.1f)),
                "boss" => MakeLit(new Color(0.7f, 0.1f, 0.8f)),
                _ => MakeLit(Color.gray),
            };
        }

        public Sprite GetSprite(string spriteId) => null; // 代码生成模式不使用 Sprite

        public AudioClip GetSound(string soundId) => null; // 代码生成模式无音频

        // ── 构建方法（从 BuildSafeMaterial + 各处 CreatePrimitive 集中迁移） ──

        public static Material MakeLit(Color color)
        {
            var s = Shader.Find("Universal Render Pipeline/Lit")
                 ?? Shader.Find("Standard")
                 ?? Shader.Find("Unlit/Color")
                 ?? Shader.Find("Sprites/Default");
            var mat = new Material(s);
            mat.color = color;
            return mat;
        }

        public static Material MakeUnlit(Color color)
        {
            var s = Shader.Find("Universal Render Pipeline/Unlit")
                 ?? Shader.Find("Unlit/Color")
                 ?? Shader.Find("Sprites/Default");
            var mat = new Material(s);
            mat.color = color;
            return mat;
        }

        private static GameObject BuildDefaultEnemy(string id)
        {
            var go = new GameObject($"Enemy_{id}");
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(go.transform);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            body.GetComponent<MeshRenderer>().material = MakeLit(new Color(1f, 0.15f, 0.1f));

            var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eye.name = "Eye";
            eye.transform.SetParent(go.transform);
            eye.transform.localPosition = new Vector3(0f, 1.3f, 0.55f);
            eye.transform.localScale = new Vector3(0.35f, 0.3f, 0.1f);
            eye.GetComponent<MeshRenderer>().material = MakeLit(Color.yellow);

            return go;
        }

        private static GameObject BuildBossEnemy()
        {
            var go = new GameObject("Enemy_Boss");
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "BossBody";
            body.transform.SetParent(go.transform);
            body.transform.localPosition = new Vector3(0f, 2f, 0f);
            body.transform.localScale = new Vector3(2f, 2f, 2f);
            body.GetComponent<MeshRenderer>().material = MakeLit(new Color(0.7f, 0.1f, 0.8f));

            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "BossEye";
            eye.transform.SetParent(go.transform);
            eye.transform.localPosition = new Vector3(0f, 2.5f, 1.2f);
            eye.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
            eye.GetComponent<MeshRenderer>().material = MakeLit(Color.red);
            Object.Destroy(eye.GetComponent<Collider>());

            return go;
        }

        private static GameObject BuildWeaponModel(Color bodyColor)
        {
            var go = new GameObject("WeaponModel_CodeGen");

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "GunBody";
            body.transform.SetParent(go.transform);
            body.transform.localPosition = new Vector3(0f, -0.03f, 0.3f);
            body.transform.localScale = new Vector3(0.06f, 0.1f, 0.35f);
            body.GetComponent<MeshRenderer>().material = MakeLit(bodyColor);

            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrel.name = "GunBarrel";
            barrel.transform.SetParent(go.transform);
            barrel.transform.localPosition = new Vector3(0f, 0.02f, 0.55f);
            barrel.transform.localScale = new Vector3(0.03f, 0.04f, 0.25f);
            barrel.GetComponent<MeshRenderer>().material = MakeLit(new Color(0.1f, 0.1f, 0.12f));

            var grip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            grip.name = "GunGrip";
            grip.transform.SetParent(go.transform);
            grip.transform.localPosition = new Vector3(0f, -0.12f, 0.25f);
            grip.transform.localScale = new Vector3(0.04f, 0.12f, 0.08f);
            grip.GetComponent<MeshRenderer>().material = MakeLit(new Color(0.25f, 0.2f, 0.15f));

            return go;
        }

        private static GameObject BuildHitEffect(Color color)
        {
            var go = new GameObject("HitFX_CodeGen");
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.transform.SetParent(go.transform);
            sphere.transform.localPosition = Vector3.zero;
            sphere.transform.localScale = Vector3.one * 0.1f;
            Object.Destroy(sphere.GetComponent<Collider>());
            sphere.GetComponent<MeshRenderer>().material = MakeUnlit(color);
            return go;
        }

        private static GameObject BuildMuzzleFlash()
        {
            var go = new GameObject("MuzzleFlash_CodeGen");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.transform.SetParent(go.transform);
            quad.transform.localPosition = Vector3.zero;
            quad.transform.localScale = Vector3.one * 0.15f;
            Object.Destroy(quad.GetComponent<Collider>());
            quad.GetComponent<MeshRenderer>().material = MakeUnlit(new Color(1f, 0.9f, 0.3f, 0.8f));
            return go;
        }
    }
}
