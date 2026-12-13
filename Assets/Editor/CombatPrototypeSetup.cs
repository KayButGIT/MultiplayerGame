using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public static class CombatPrototypeSetup
{
    private const string ClassFolder = "Assets/Resources/CombatClasses";
    private const string AnimatorPath = "Assets/Resources/CombatClasses/CombatPlaceholder.controller";
    private const string EffectsRoot = "Assets/CombatEffects";

    [MenuItem("Tools/Combat Prototype/Set Up Current Scene")]
    public static void SetUpCurrentScene()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder(ClassFolder);
        ClassConfiguration[] classes = EnsureClassConfigurations();
        AnimatorController animatorController = EnsureAnimatorController();
        EnsureCombatEffects(classes);

        GameObject root = GameObject.Find("CombatPrototype");
        if (root == null)
            root = new GameObject("CombatPrototype");

        Transform spawnPoint = FindOrCreateChild(root.transform, "PlayerSpawnPoint");
        spawnPoint.position = Vector3.zero;

        GameObject cameraObject = GameObject.FindGameObjectWithTag("MainCamera");
        if (cameraObject == null)
        {
            Camera foundCamera = Object.FindFirstObjectByType<Camera>();
            cameraObject = foundCamera != null ? foundCamera.gameObject : null;
        }
        ThirdPersonCameraController cameraController = null;
        if (cameraObject != null)
        {
            cameraController = cameraObject.GetComponent<ThirdPersonCameraController>();
            if (cameraController == null)
                cameraController = Undo.AddComponent<ThirdPersonCameraController>(cameraObject);
        }

        PlayerSpawner spawner = root.GetComponent<PlayerSpawner>();
        if (spawner == null)
            spawner = Undo.AddComponent<PlayerSpawner>(root);
        spawner.Configure(spawnPoint, cameraController, animatorController);
        EditorUtility.SetDirty(spawner);

        CombatUIManager ui = root.GetComponent<CombatUIManager>();
        if (ui == null)
            ui = Undo.AddComponent<CombatUIManager>(root);

        ClassSelectionManager selection = root.GetComponent<ClassSelectionManager>();
        if (selection == null)
            selection = Undo.AddComponent<ClassSelectionManager>(root);
        selection.Configure(classes, spawner, ui);
        EditorUtility.SetDirty(selection);

        EnsureEventSystem();
        EnsureDummy(root.transform, "Dummy", "TrainingDummy_1", new Vector3(4f, 1f, 6f), classes[0], animatorController, false, false);
        EnsureDummy(root.transform, "Dummy 2", "TrainingDummy_2", new Vector3(-4f, 1f, 6f), classes[2], animatorController, false, false);
        EnsureDummy(root.transform, "Attack dummy", "TrainingDummy_3", new Vector3(0f, 1f, 2.6f), classes[1], animatorController, true, true);

        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.InvalidOperationException("The active scene could not be saved.");
        Debug.Log("Combat prototype setup complete: four class assets, selection UI, player spawn, camera, and three training dummies.");
    }

    private static ClassConfiguration[] EnsureClassConfigurations()
    {
        ClassConfiguration[] result = new ClassConfiguration[4];
        for (int i = 0; i < result.Length; i++)
        {
            string className = "Class " + (i + 1);
            string path = ClassFolder + "/Class" + (i + 1) + ".asset";
            ClassConfiguration configuration = AssetDatabase.LoadAssetAtPath<ClassConfiguration>(path);
            if (configuration == null)
            {
                configuration = ScriptableObject.CreateInstance<ClassConfiguration>();
                configuration.className = className;
                AssetDatabase.CreateAsset(configuration, path);
                EditorUtility.SetDirty(configuration);
            }
            result[i] = configuration;
        }
        return result;
    }

    private static AnimatorController EnsureAnimatorController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);
            AddParameter(controller, "Speed", AnimatorControllerParameterType.Float);
            AddParameter(controller, "Grounded", AnimatorControllerParameterType.Bool);
            AddParameter(controller, "Running", AnimatorControllerParameterType.Bool);
            AddParameter(controller, "Idle", AnimatorControllerParameterType.Bool);
            AddParameter(controller, "Walking", AnimatorControllerParameterType.Bool);
            AddParameter(controller, "Jumping", AnimatorControllerParameterType.Bool);
            AddParameter(controller, "Attack", AnimatorControllerParameterType.Trigger);
            AddParameter(controller, "Slash1", AnimatorControllerParameterType.Trigger);
            AddParameter(controller, "Slash2", AnimatorControllerParameterType.Trigger);
            AddParameter(controller, "Slash3", AnimatorControllerParameterType.Trigger);
            AddParameter(controller, "Kick", AnimatorControllerParameterType.Trigger);
            AddParameter(controller, "ComboStage", AnimatorControllerParameterType.Int);
            AddParameter(controller, "Parry", AnimatorControllerParameterType.Trigger);
            AddParameter(controller, "Dodge", AnimatorControllerParameterType.Trigger);
            AddParameter(controller, "Hit", AnimatorControllerParameterType.Trigger);
            AddParameter(controller, "Stunned", AnimatorControllerParameterType.Trigger);
            AddParameter(controller, "Dead", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            string[] stateNames =
            {
                "Idle", "Walking", "Running", "Jumping", "Attacking",
                "Slash1", "Slash2", "Slash3", "Kick", "Parrying",
                "Dodging", "HitReaction", "Stunned", "Death"
            };
            AnimatorState idle = null;
            for (int i = 0; i < stateNames.Length; i++)
            {
                AnimatorState state = machine.AddState(stateNames[i], new Vector3(280f, 80f + i * 55f, 0f));
                if (stateNames[i] == "Idle")
                    idle = state;
            }
            machine.defaultState = idle;
            EditorUtility.SetDirty(controller);
        }
        AddParameter(controller, "Slash1", AnimatorControllerParameterType.Trigger);
        AddParameter(controller, "Slash2", AnimatorControllerParameterType.Trigger);
        AddParameter(controller, "Slash3", AnimatorControllerParameterType.Trigger);
        AddParameter(controller, "Kick", AnimatorControllerParameterType.Trigger);
        AddParameter(controller, "ComboStage", AnimatorControllerParameterType.Int);
        return controller;
    }

    private static void AddParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        foreach (AnimatorControllerParameter parameter in controller.parameters)
        {
            if (parameter.name == name)
                return;
        }
        controller.AddParameter(name, type);
    }

    private static void EnsureCombatEffects(ClassConfiguration[] classes)
    {
        EnsureFolder(EffectsRoot);
        EnsureFolder(EffectsRoot + "/Textures");
        EnsureFolder(EffectsRoot + "/Materials");
        EnsureFolder(EffectsRoot + "/Prefabs");

        Texture2D bloodTexture = EnsureEffectTexture(EffectsRoot + "/Textures/BloodSplatter.asset", false);
        Texture2D parryTexture = EnsureEffectTexture(EffectsRoot + "/Textures/ParryBurst.asset", true);
        Material bloodMaterial = EnsureEffectMaterial(
            EffectsRoot + "/Materials/BloodParticle.mat",
            bloodTexture,
            new Color(0.9f, 0.025f, 0.015f));
        Material parryMaterial = EnsureEffectMaterial(
            EffectsRoot + "/Materials/ParryParticle.mat",
            parryTexture,
            new Color(1f, 0.72f, 0.22f));
        ParticleSystem bloodEffect = EnsureParticlePrefab(
            EffectsRoot + "/Prefabs/BloodHit.prefab",
            "BloodHit",
            bloodMaterial,
            new Color(0.9f, 0.025f, 0.015f),
            12,
            2.4f,
            4.2f,
            0.12f,
            0.24f,
            0.52f,
            0.2f);
        ParticleSystem parryEffect = EnsureParticlePrefab(
            EffectsRoot + "/Prefabs/ParryBurst.prefab",
            "ParryBurst",
            parryMaterial,
            new Color(1f, 0.78f, 0.3f),
            16,
            3.2f,
            5.2f,
            0.14f,
            0.28f,
            0.42f,
            0f);

        for (int i = 0; i < classes.Length; i++)
        {
            classes[i].swordHitEffect = bloodEffect;
            classes[i].damageEffect = bloodEffect;
            classes[i].successfulParryEffect = parryEffect;
            EditorUtility.SetDirty(classes[i]);
        }
        AssetDatabase.SaveAssets();
    }

    private static Texture2D EnsureEffectTexture(string path, bool parry)
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture != null)
            return texture;

        const int size = 64;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        texture.name = System.IO.Path.GetFileNameWithoutExtension(path);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float radius = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha;

                if (parry)
                {
                    float angle = Mathf.Atan2(ny, nx);
                    float sector = Mathf.PI / 6f;
                    float rayAngle = Mathf.Abs(Mathf.Repeat(angle + sector * 0.5f, sector) - sector * 0.5f);
                    float rayWidth = 0.008f + 0.075f * (1f - radius);
                    float rays = 1f - Mathf.SmoothStep(rayWidth * 0.45f, rayWidth, rayAngle);
                    float core = 1f - Mathf.SmoothStep(0.06f, 0.32f, radius);
                    alpha = Mathf.Max(core, rays * (1f - Mathf.SmoothStep(0.65f, 1f, radius)));
                }
                else
                {
                    float angle = Mathf.Atan2(ny, nx);
                    float edge = 0.36f + 0.045f * Mathf.Sin(angle * 5f) + 0.025f * Mathf.Sin(angle * 11f);
                    alpha = 1f - Mathf.SmoothStep(edge - 0.025f, edge + 0.025f, radius);
                    Vector2[] drops =
                    {
                        new Vector2(0.05f, 0.57f),
                        new Vector2(-0.49f, 0.22f),
                        new Vector2(0.52f, 0.13f),
                        new Vector2(-0.31f, -0.5f),
                        new Vector2(0.36f, -0.43f),
                        new Vector2(-0.76f, -0.05f),
                        new Vector2(0.78f, 0.48f)
                    };
                    for (int i = 0; i < drops.Length; i++)
                    {
                        float dropRadius = i < 5 ? 0.075f : 0.048f;
                        float distance = Vector2.Distance(new Vector2(nx, ny), drops[i]);
                        float drop = 1f - Mathf.SmoothStep(dropRadius * 0.65f, dropRadius, distance);
                        alpha = Mathf.Max(alpha, drop);
                    }
                }

                alpha = Mathf.Clamp01(alpha);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private static Material EnsureEffectMaterial(string path, Texture2D texture, Color tint)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                throw new System.InvalidOperationException("The URP unlit shader required for combat particles was not found.");

            material = new Material(shader);
            material.name = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(material, path);
        }

        material.mainTexture = texture;
        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", texture);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", tint);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", tint);
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static ParticleSystem EnsureParticlePrefab(
        string path,
        string effectName,
        Material material,
        Color startColor,
        short burstCount,
        float minimumSpeed,
        float maximumSpeed,
        float minimumSize,
        float maximumSize,
        float lifetime,
        float gravity)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null)
        {
            ParticleSystem existing = prefab.GetComponent<ParticleSystem>();
            if (existing == null)
                throw new System.InvalidOperationException("Combat effect prefab has no ParticleSystem: " + path);
            return existing;
        }

        GameObject effect = new GameObject(effectName);
        ParticleSystem particles = effect.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.duration = lifetime;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minimumSpeed, maximumSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minimumSize, maximumSize);
        main.startColor = startColor;
        main.gravityModifier = gravity;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, burstCount) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.08f;
        shape.radiusThickness = 0f;
        shape.randomDirectionAmount = 0.8f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fade);

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particles.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 0f));

        ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = material;
        renderer.sortMode = ParticleSystemSortMode.Distance;

        PrefabUtility.SaveAsPrefabAsset(effect, path);
        Object.DestroyImmediate(effect);
        AssetDatabase.SaveAssets();

        GameObject savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        ParticleSystem savedParticles = savedPrefab != null ? savedPrefab.GetComponent<ParticleSystem>() : null;
        if (savedParticles == null)
            throw new System.InvalidOperationException("Could not save combat effect prefab: " + path);
        return savedParticles;
    }

    private static void EnsureDummy(
        Transform parent,
        string name,
        string previousName,
        Vector3 position,
        ClassConfiguration configuration,
        RuntimeAnimatorController animatorController,
        bool attackEnabled,
        bool hasSword)
    {
        GameObject dummy = GameObject.Find(name);
        if (dummy == null && !string.IsNullOrEmpty(previousName))
            dummy = GameObject.Find(previousName);
        if (dummy == null)
        {
            dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Undo.RegisterCreatedObjectUndo(dummy, "Create training dummy");
            dummy.name = name;
        }
        dummy.name = name;
        dummy.transform.SetParent(parent, true);
        dummy.transform.position = position;

        PlayerHealth health = GetOrAdd<PlayerHealth>(dummy);
        GetOrAdd<ParrySystem>(dummy);
        GetOrAdd<DodgeSystem>(dummy);
        GetOrAdd<PlayerCombat>(dummy);
        Combatant combatant = GetOrAdd<Combatant>(dummy);
        CombatDummyAI ai = GetOrAdd<CombatDummyAI>(dummy);
        ai.SetAttackEnabled(attackEnabled);
        GetOrAdd<WorldHealthBar>(dummy);
        if (hasSword)
        {
            GetOrAdd<PlayerSwordVisual>(dummy);
            GetOrAdd<PlayerKickVisual>(dummy);
        }
        Transform staleHitbox = dummy.transform.Find("AttackHitboxVisualization");
        if (staleHitbox != null)
            Undo.DestroyObjectImmediate(staleHitbox.gameObject);
        Animator animator = dummy.GetComponent<Animator>();
        if (animator == null)
            animator = Undo.AddComponent<Animator>(dummy);
        animator.runtimeAnimatorController = animatorController;
        animator.applyRootMotion = false;
        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(ai);
        combatant.Initialize(configuration);
        EditorUtility.SetDirty(combatant);
        EditorUtility.SetDirty(health);
        EditorUtility.SetDirty(dummy);
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(target);
    }

    private static Transform FindOrCreateChild(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null)
            return child;

        GameObject childObject = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(childObject, "Create player spawn point");
        childObject.transform.SetParent(parent, false);
        return childObject.transform;
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(eventSystemObject, "Create EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
        }
        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
            inputModule = Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
        inputModule.AssignDefaultActions();
        EditorUtility.SetDirty(eventSystem.gameObject);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string folderName = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }
}
