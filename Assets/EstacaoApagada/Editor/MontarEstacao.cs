using System.IO;
using System.Linq;
using TMPro;
using Spine.Unity;
using UnityEditor;
using Unity.Cinemachine;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.Timeline;
using UnityEngine.UI;

public static class MontarEstacao
{
    const string Root = "Assets/EstacaoApagada";
    const string Data = Root + "/Cenario";
    const string Scene = Root + "/EstacaoApagada.unity";
    const string AxelFolder = "Assets/Gamelauncher Studio/Axel Storm";
    static readonly Color Ink = ColorOf("#091322"), Cyan = ColorOf("#6FF6DB"), Text = ColorOf("#EAF8FF");
    static Material dark, steel, amber, glow;
    static int terrain;
    const float DoorX = 48.52f;

    [MenuItem("Estação Apagada/Montar fase")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Data);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        AddLayers();
        dark = MakeMaterial("Grafite", "#122339");
        steel = MakeMaterial("Metal", "#385875");
        amber = MakeMaterial("Âmbar", "#EBA453", true);
        glow = MakeMaterial("Energia", "#4DDBCF", true);
        var floor = MakeTile("Piso", "#30445A", "#72A2A8");
        var wall = MakeTile("Parede", "#182A40", "#223B56");
        var stripe = MakeTile("Acabamento", "#173244", "#50A9A4");
        BuildPalette(floor, wall, stripe);
        var grid = new GameObject("Grid industrial", typeof(Grid)).transform;
        var background = Map(grid, "Paredes", "Estação fundo", 7);
        var ground = Map(grid, "Piso e colisão", "Estação piso", 0);
        var foreground = Map(grid, "Acabamento", "Estação frente", -.9f);
        for (int x = -18; x < 60; x++)
        {
            for (int y = -2; y < 12; y++) background.SetTile(new Vector3Int(x, y, 0), wall);
            ground.SetTile(new Vector3Int(x, -1, 0), floor);
            foreground.SetTile(new Vector3Int(x, -2, 0), stripe);
        }
        ground.gameObject.layer = terrain;
        ground.gameObject.AddComponent<TilemapCollider2D>();

        var scenery = new GameObject("Estrutura 3D").transform;
        BuildDepth(scenery);
        DecoracaoEstacao.Build(scenery);
        Box(scenery, "Viga", new Vector3(20, 5.75f, 3.8f), new Vector3(73, .28f, .7f), steel);
        BuildObstacle(scenery, "Caixa de manutenção", -3.35f, 1.7f, 1.16f);
        BuildObstacle(scenery, "Carga de armazenamento", 13.9f, 2.05f, 1.2f);
        BuildObstacle(scenery, "Plataforma do segundo fusível", 20.15f, 2.8f, 1.0f);
        BuildObstacle(scenery, "Caixa de distribuição", 32.4f, 1.9f, 1.25f);
        BuildObstacle(scenery, "Barreira antes do painel", 41.5f, 1.8f, 1.1f);
        BuildSectorFrame(scenery, 10f, "Armazenamento", amber);
        BuildSectorFrame(scenery, 28f, "Distribuição", glow);

        var doorFrame = new GameObject("Trilho da porta").transform;
        doorFrame.SetParent(scenery, false);
        doorFrame.localPosition = new Vector3(DoorX, 0, .48f);
        var door = Box(doorFrame, "Porta", new Vector3(0, 1.46f, 0), new Vector3(1.25f, 2.92f, 1.25f), steel);
        door.gameObject.layer = terrain;
        door.gameObject.AddComponent<BoxCollider2D>();
        Box(door, "Corte de luz", new Vector3(0, 0, -.53f), new Vector3(.075f, .82f, .04f), amber);
        foreach (float x in new[] {DoorX - .75f, DoorX + .75f})
            Box(scenery, "Batente", new Vector3(x, 1.55f, 1f), new Vector3(.31f, 3.1f, 2.45f), dark);
        Box(scenery, "Lintel", new Vector3(DoorX, 3.17f, 1f), new Vector3(1.85f, .34f, 2.45f), steel);
        Box(scenery, "Soleira do túnel", new Vector3(DoorX, -.065f, 1.15f), new Vector3(1.3f, .1f, 2.9f), steel);
        Box(scenery, "Fundo iluminado do túnel", new Vector3(DoorX, 1.52f, 2.24f), new Vector3(1.35f, 3, .1f), dark);
        for (int side = -1; side <= 1; side += 2)
            Box(scenery, "Luz do batente", new Vector3(DoorX + side * .78f, 1.6f, -.26f),
                new Vector3(.065f, 2.55f, .04f), glow);
        var light = new GameObject("Luz 3D do painel", typeof(Light)).GetComponent<Light>();
        light.transform.position = new Vector3(DoorX - 1.52f, 2.15f, -1.9f);
        light.type = LightType.Point;
        light.color = Cyan;
        light.range = 5;
        light.intensity = 1.5f;
        var key = new GameObject("Luz 3D principal", typeof(Light)).GetComponent<Light>();
        key.type = LightType.Directional;
        key.color = ColorOf("#C2DDFF");
        key.intensity = 1.55f;
        key.shadows = LightShadows.Soft;
        key.transform.rotation = Quaternion.Euler(52, -34, 0);
        var panel = Trigger("Painel de energia", new Vector2(DoorX - 2.52f, .95f), new Vector2(1.65f, 1.9f));
        Box(panel.transform, "Terminal", new Vector3(0, -.25f, .45f), new Vector3(.66f, 1.35f, .65f), dark);
        Box(panel.transform, "Tela", new Vector3(0, .13f, .08f), new Vector3(.44f, .27f, .15f), glow);

        var root = new GameObject("Fluxo da Estação Apagada");
        var game = root.AddComponent<EstacaoJogo>();
        var player = new GameObject("Jogador • Axel");
        player.transform.position = new Vector3(-8.7f, .86f, -.15f);
        game.player = player.AddComponent<Rigidbody2D>();
        game.player.gravityScale = 2;
        game.player.freezeRotation = true;
        game.player.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        game.player.interpolation = RigidbodyInterpolation2D.Interpolate;
        var shell = player.AddComponent<CapsuleCollider2D>();
        shell.size = new Vector2(.7f, 1.68f);
        var movementSurface = new PhysicsMaterial2D("Movimento sem atrito") {friction = 0, bounciness = 0};
        Save(movementSurface, "Movimento sem atrito.asset");
        shell.sharedMaterial = movementSurface;
        game.shell = shell;
        game.solids = 1 << terrain;
        game.visual = new GameObject("Visual do Axel").transform;
        game.visual.SetParent(player.transform, false);
        MakeAxel(game);
        game.pickups = new Collider2D[3];
        game.fuseModels = new Transform[3];
        BuildFuse(game, scenery, 0, new Vector2(.55f, .98f));
        BuildFuse(game, scenery, 1, new Vector2(20.15f, 2.35f));
        BuildFuse(game, scenery, 2, new Vector2(36.8f, .98f));
        game.panel = panel;
        game.exit = Trigger("Saída", new Vector2(DoorX + 1.26f, .9f), new Vector2(.7f, 1.8f));
        game.powerLight = light;
        Wall(-10.8f);
        Wall(51.15f);

        var camera = new GameObject("Câmera principal", typeof(Camera)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.fieldOfView = 34f;
        camera.transform.position = new Vector3(-2.7f, 5.25f, -17f);
        camera.transform.LookAt(new Vector3(0, 1.6f, 1.5f));
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Ink;
        SetRenderer(camera);
        BuildCutscene(game, door, camera);
        BuildUI(game);
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(scene, Scene);
        var otherScenes = EditorBuildSettings.scenes.Where(entry => entry.path != Scene);
        EditorBuildSettings.scenes = new[] {new EditorBuildSettingsScene(Scene, true)}.Concat(otherScenes).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("ESTAÇÃO_APAGADA_GERADA " + Scene);
    }

    static void BuildObstacle(Transform scenery, string name, float x, float width, float height)
    {
        var obstacle = Box(scenery, name, new Vector3(x, height / 2, .1f),
            new Vector3(width, height, 1.6f), steel);
        obstacle.gameObject.layer = terrain;
        obstacle.gameObject.AddComponent<BoxCollider2D>();
        for (int i = -1; i <= 1; i++)
            Box(scenery, "Faixa de segurança", new Vector3(x + i * width / 4, height * .72f, -.73f),
                new Vector3(.23f, .11f, .05f), amber);
    }

    static void BuildSectorFrame(Transform scenery, float x, string name, Material accent)
    {
        Box(scenery, "Portal do setor " + name, new Vector3(x, 4.48f, 1.25f), new Vector3(.84f, .45f, 6.25f), steel);
        Box(scenery, "Suporte no fundo " + name, new Vector3(x, 2.36f, 4.12f), new Vector3(.83f, 4.72f, .64f), dark);
        Box(scenery, "Luz do setor " + name, new Vector3(x, 4.21f, .7f), new Vector3(.58f, .09f, 4.5f), accent);
    }

    static void BuildFuse(EstacaoJogo game, Transform scenery, int index, Vector2 position)
    {
        var fuse = Trigger($"Fusível {index + 1}", position, new Vector2(1.12f, index == 1 ? .58f : 1.25f));
        var model = new GameObject("Modelo 3D do fusível").transform;
        model.SetParent(fuse.transform, false);
        MakeCell(model);
        game.pickups[index] = fuse;
        game.fuseModels[index] = model;
        float standY = index == 1 ? 1.12f : .14f;
        Box(scenery, $"Base do fusível {index + 1}", new Vector3(position.x, standY, .15f),
            new Vector3(.9f, .27f, .75f), dark);
        Box(scenery, "Indicador da base", new Vector3(position.x, standY + .04f, -.242f),
            new Vector3(.67f, .085f, .04f), glow);
        var beacon = new GameObject($"Luz do fusível {index + 1}", typeof(Light)).GetComponent<Light>();
        beacon.transform.position = new Vector3(position.x, position.y + .43f, -.72f);
        beacon.type = LightType.Point;
        beacon.color = Cyan;
        beacon.range = 2.6f;
        beacon.intensity = 4.5f;
    }

    static void BuildDepth(Transform scenery)
    {
        var deck = new GameObject("Plataforma 3D e camadas de profundidade").transform;
        deck.SetParent(scenery, false);
        var deckMetal = MakeMaterial("Chapa do convés", "#273A4C");
        var frontMetal = MakeMaterial("Estrutura em primeiro plano", "#0D1A2B");
        Box(deck, "Convés do corredor", new Vector3(20, -.32f, 1.28f), new Vector3(73, .58f, 6.55f), deckMetal);
        Box(deck, "Travessa frontal", new Vector3(20, -.57f, -2.03f), new Vector3(73, .33f, .26f), steel);
        Box(deck, "Guia do piso", new Vector3(20, -.005f, 1.83f), new Vector3(72.5f, .06f, .1f), glow);
        Box(deck, "Duto no fundo", new Vector3(20, 5.05f, 5.2f), new Vector3(74, .42f, .85f), dark);
        for (int x = -16; x <= 56; x += 2)
        {
            Box(deck, "Junta transversal do piso", new Vector3(x, -.028f, 1.38f),
                new Vector3(.055f, .025f, 6.1f), dark);
            Box(deck, "Ancoragem frontal", new Vector3(x, -.75f, -2.18f), new Vector3(.24f, .59f, .32f), frontMetal);
        }
        Box(deck, "Tubulação acima do caminho", new Vector3(20, 5.25f, -2.6f),
            new Vector3(73, .25f, .52f), frontMetal);
        foreach (float x in new[] {-12.15f, 10f, 28f, 52.5f})
        {
            Box(deck, "Coluna em primeiro plano", new Vector3(x, 4.45f, -2.6f),
                new Vector3(.48f, 1.72f, .76f), frontMetal);
            Box(deck, "Luz de manutenção", new Vector3(x, 4.12f, -3),
                new Vector3(.31f, .12f, .06f), amber);
        }
    }

    static void BuildCutscene(EstacaoJogo game, Transform door, Camera camera)
    {
        var cinematic = new GameObject("Plano aproximado da porta");
        cinematic.transform.position = new Vector3(DoorX - 2.62f, 3.95f, -8.9f);
        cinematic.transform.LookAt(new Vector3(DoorX - .17f, 1.8f, .72f));
        var brain = camera.gameObject.AddComponent<CinemachineBrain>();
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, .35f);
        var wide = new GameObject("Cinemachine • plano geral").AddComponent<CinemachineCamera>();
        wide.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
        game.gameplayCamera = wide.transform;
        wide.Lens.FieldOfView = 34f;
        var close = cinematic.AddComponent<CinemachineCamera>();
        close.Lens.FieldOfView = 32f;
        close.Priority = 20;
        close.enabled = false;
        game.cinematicCamera = close;

        var director = new GameObject("Timeline • religar estação", typeof(PlayableDirector)).GetComponent<PlayableDirector>();
        director.playOnAwake = false;
        director.extrapolationMode = DirectorWrapMode.None;
        var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
        Save(timeline, "Religar estação.playable");
        Animate(timeline, director, door,
            AnimationCurve.EaseInOut(0, door.localPosition.y, 2.35f, 4.55f));
        game.door = door;
        director.playableAsset = timeline;
        game.cutscene = director;
    }

    static void Animate(TimelineAsset timeline, PlayableDirector director, Transform door, AnimationCurve curve)
    {
        var track = timeline.CreateTrack<AnimationTrack>(null, "Porta sobe");
        var animation = new AnimationClip {name = "Abertura da porta"};
        animation.SetCurve(door.name, typeof(Transform), "m_LocalPosition.y", curve);
        AssetDatabase.AddObjectToAsset(animation, timeline);
        var clip = track.CreateClip(animation);
        clip.duration = 2.35;
        director.SetGenericBinding(track, door.parent.gameObject.AddComponent<Animator>());
    }

    static void SetRenderer(Camera camera)
    {
        var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (!pipeline) return;
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Data + "/Renderer 3D.asset");
        if (!renderer)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            Save(renderer, "Renderer 3D.asset");
        }
        var serialized = new SerializedObject(pipeline);
        var list = serialized.FindProperty("m_RendererDataList");
        int index = 0;
        for (; index < list.arraySize; index++)
            if (list.GetArrayElementAtIndex(index).objectReferenceValue == renderer) break;
        if (index == list.arraySize)
        {
            list.InsertArrayElementAtIndex(index);
            list.GetArrayElementAtIndex(index).objectReferenceValue = renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        camera.GetUniversalAdditionalCameraData().SetRenderer(index);
    }

    static void MakeAxel(EstacaoJogo game)
    {
        var source = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(AxelFolder + "/Atlas/Axel Storm_SkeletonData.asset");
        var skeleton = PrepareAxelAtlas(source);
        var visual = new GameObject("Axel Storm • Spine");
        visual.transform.SetParent(game.visual, false);
        visual.transform.localPosition = new Vector3(0, -.83f, -.08f);
        visual.transform.localScale = Vector3.one * .127f;
        game.axel = SkeletonAnimation.AddToGameObject(visual, skeleton);
        game.axel.loop = true;
        game.axel.AnimationName = "Idle";
        var renderer = visual.GetComponent<MeshRenderer>();
        renderer.sortingLayerName = "Estação jogador";
        visual.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingLayerName = "Estação jogador";
    }

    static SkeletonDataAsset PrepareAxelAtlas(SkeletonDataAsset source)
    {
        string dataPath = Data + "/Axel para luz linear.asset";
        var existing = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(dataPath);
        if (existing) return existing;

        var original = (SpineAtlasAsset)source.atlasAssets[0];
        string folder = Data + "/Atlas Axel";
        Directory.CreateDirectory(folder);
        var materials = new Material[original.materials.Length];
        for (int i = 0; i < materials.Length; i++)
        {
            var originalMaterial = original.materials[i];
            var originalTexture = originalMaterial.mainTexture;
            string texturePath = folder + "/" + originalTexture.name + ".png";
            var readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            readable.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(originalTexture)));
            var pixels = readable.GetPixels32();
            for (int pixel = 0; pixel < pixels.Length; pixel++)
            {
                var color = pixels[pixel];
                if (color.a == 0 || color.a == 255) continue;
                pixels[pixel] = new Color32(Unpremultiply(color.r, color.a), Unpremultiply(color.g, color.a),
                    Unpremultiply(color.b, color.a), color.a);
            }
            readable.SetPixels32(pixels);
            readable.Apply();
            File.WriteAllBytes(texturePath, readable.EncodeToPNG());
            Object.DestroyImmediate(readable);
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var material = new Material(originalMaterial);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            material.SetFloat("_StraightAlphaInput", 1);
            material.EnableKeyword("_STRAIGHT_ALPHA_INPUT");
            AssetDatabase.CreateAsset(material, folder + "/Página " + i + ".mat");
            materials[i] = material;
        }

        string atlasPath = folder + "/Axel Storm.atlas.txt";
        File.WriteAllText(atlasPath, original.atlasFile.text.Replace("pma:true", "pma:false"));
        AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceSynchronousImport);
        var atlas = SpineAtlasAsset.CreateRuntimeInstance(AssetDatabase.LoadAssetAtPath<TextAsset>(atlasPath), materials, false);
        AssetDatabase.CreateAsset(atlas, folder + "/Atlas Axel.asset");
        var skeleton = Object.Instantiate(source);
        skeleton.atlasAssets = new AtlasAssetBase[] {atlas};
        skeleton.Clear();
        AssetDatabase.CreateAsset(skeleton, dataPath);
        return skeleton;
    }

    static byte Unpremultiply(byte channel, byte alpha) => (byte)Mathf.Min(255, (channel * 255 + alpha / 2) / alpha);

    static void MakeCell(Transform parent)
    {
        const string cellPath = "Assets/Energy/Type 2/EnergyCell_2/Prefabs/EnergyCell_2_1.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(cellPath);
        if (!prefab)
        {
            Box(parent, "Célula", Vector3.zero, new Vector3(.4f, .8f, .4f), glow);
            return;
        }
        var model = InstantiatePrefab(prefab, parent);
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            renderer.sharedMaterials = renderer.sharedMaterials.Select(original =>
            {
                if (!original) return glow;
                string name = "Célula " + original.name;
                var material = AssetDatabase.LoadAssetAtPath<Material>(Data + "/" + name + ".asset");
                if (material) return material;
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) {name = name};
                if (original.HasProperty("_MainTex")) material.SetTexture("_BaseMap", original.GetTexture("_MainTex"));
                if (original.HasProperty("_EmissionMap") && original.GetTexture("_EmissionMap"))
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetTexture("_EmissionMap", original.GetTexture("_EmissionMap"));
                    material.SetColor("_EmissionColor", Color.white * 1.5f);
                }
                material.SetFloat("_Metallic", .42f);
                Save(material, name + ".asset");
                return material;
            }).ToArray();
        }
        float scale = .88f / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        model.transform.localScale *= scale;
        model.transform.position = parent.position + (model.transform.position - bounds.center) * scale;
        foreach (var collider in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
    }

    static GameObject InstantiatePrefab(GameObject prefab, Transform parent)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.localPosition = Vector3.zero;
        return instance;
    }

    static void BuildUI(EstacaoJogo game)
    {
        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        var parent = canvas.transform;

        game.menu = Screen(parent, "Menu inicial");
        var card = Panel(game.menu.transform, "Cartão", ".5", Vector2.zero, new Vector2(680, 430), Ink);
        Label(card, "ESTAÇÃO APAGADA", new Vector2(0, 106), new Vector2(620, 84), 52, Text);
        Label(card, "Recolha três fusíveis e religue a saída.", new Vector2(0, 39), new Vector2(620, 56), 25, Cyan);
        Button(card, "Jogar", new Vector2(0, -42), game.Play);
        Button(card, "Sair", new Vector2(0, -107), game.Quit, false);
        Label(card, "A / D ou setas  •  Espaço para pular  •  E para instalar", new Vector2(0, -170),
            new Vector2(630, 40), 19, Text);

        game.hud = Screen(parent, "HUD");
        var mission = Panel(game.hud.transform, "Objetivo", "top", new Vector2(0, -42), new Vector2(640, 54), Ink);
        game.objective = Label(mission, "Explore a estação e recolha os fusíveis", new Vector2(0, -8), new Vector2(610, 35), 22, Text);
        game.sector = Label(mission, "01   MANUTENÇÃO", new Vector2(0, 16), new Vector2(610, 18), 12, Cyan);
        var inventory = Panel(game.hud.transform, "Inventário", "bottom", new Vector2(0, 59), new Vector2(346, 92), Ink);
        Label(inventory, "FUSÍVEIS", new Vector2(-97, 14), new Vector2(120, 24), 16, Cyan);
        game.slot = Label(inventory, "0 / 3", new Vector2(-97, -14), new Vector2(120, 28), 22, Text);
        game.inventoryIcons = new GameObject[game.pickups.Length];
        for (int i = 0; i < game.inventoryIcons.Length; i++)
        {
            var well = Panel(inventory, $"Slot {i + 1}", ".5", new Vector2(-23 + i * 60, 0), new Vector2(49, 52),
                ColorOf("#21405A"));
            Label(well, (i + 1).ToString(), new Vector2(0, -15), new Vector2(45, 15), 12, Text);
            var icon = Panel(well, "Ícone do fusível", ".5", new Vector2(0, 6), new Vector2(24, 16), Cyan);
            Panel(icon, "Polo", ".5", new Vector2(14, 0), new Vector2(4, 7), Cyan);
            game.inventoryIcons[i] = icon.gameObject;
            icon.gameObject.SetActive(false);
        }
        game.hud.SetActive(false);

        game.ending = Screen(parent, "Tela de vitória");
        var finish = Panel(game.ending.transform, "Cartão", ".5", Vector2.zero, new Vector2(600, 334), Ink);
        Label(finish, "ENERGIA RESTAURADA", new Vector2(0, 82), new Vector2(560, 77), 44, Cyan);
        Label(finish, "Você saiu da estação.", new Vector2(0, 22), new Vector2(530, 45), 25, Text);
        Button(finish, "Voltar ao menu", new Vector2(0, -70), game.Restart);
        game.ending.SetActive(false);
    }

    static GameObject Screen(Transform parent, string name)
    {
        var node = new GameObject(name, typeof(RectTransform), typeof(Image));
        node.transform.SetParent(parent, false);
        var rect = (RectTransform)node.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = node.GetComponent<Image>();
        image.color = name == "HUD" ? Color.clear : new Color(.02f, .05f, .1f, .72f);
        image.raycastTarget = false;
        return node;
    }

    static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    static RectTransform Panel(Transform parent, string name, string anchor, Vector2 position, Vector2 size, Color color)
    {
        var rect = Rect(parent, name, position, size);
        float y = anchor == "top" ? 1 : anchor == "bottom" ? 0 : .5f;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, y);
        rect.anchoredPosition = position;
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    static TMP_Text Label(Transform parent, string value, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var label = Rect(parent, value, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        label.text = value;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = fontSize;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    static void Button(Transform parent, string title, Vector2 position, UnityEngine.Events.UnityAction action, bool primary = true)
    {
        var rect = Panel(parent, title, ".5", position, new Vector2(254, 52), primary ? Cyan : ColorOf("#274258"));
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.targetGraphic.raycastTarget = true;
        UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
        Label(rect, title, Vector2.zero, new Vector2(244, 46), 24, primary ? Ink : Text);
    }

    static void AddLayers()
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers");
        terrain = 8;
        while (terrain < layers.arraySize && !string.IsNullOrEmpty(layers.GetArrayElementAtIndex(terrain).stringValue)
            && layers.GetArrayElementAtIndex(terrain).stringValue != "Estação terreno") terrain++;
        if (terrain == layers.arraySize) throw new System.InvalidOperationException("O projeto precisa de uma Layer livre para o piso.");
        layers.GetArrayElementAtIndex(terrain).stringValue = "Estação terreno";
        var sorting = tags.FindProperty("m_SortingLayers");
        string[] names = {"Estação fundo", "Estação piso", "Estação jogador", "Estação frente"};
        for (int i = 0; i < names.Length; i++)
        {
            string name = names[i];
            if (Enumerable.Range(0, sorting.arraySize).Any(index =>
                sorting.GetArrayElementAtIndex(index).FindPropertyRelative("name").stringValue == name)) continue;
            int next = sorting.arraySize;
            sorting.InsertArrayElementAtIndex(next);
            var layer = sorting.GetArrayElementAtIndex(next);
            layer.FindPropertyRelative("name").stringValue = name;
            layer.FindPropertyRelative("uniqueID").longValue = 1829177001 + i;
            layer.FindPropertyRelative("locked").boolValue = false;
        }
        tags.ApplyModifiedPropertiesWithoutUndo();
    }

    static Tilemap Map(Transform grid, string name, string sorting, float depth)
    {
        var node = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        node.transform.SetParent(grid, false);
        node.transform.localPosition = new Vector3(0, 0, depth);
        node.GetComponent<TilemapRenderer>().sortingLayerName = sorting;
        return node.GetComponent<Tilemap>();
    }

    static void BuildPalette(params Tile[] tiles)
    {
        string path = Data + "/Estação Industrial.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
        GridPaletteUtility.CreateNewPalette(Data, "Estação Industrial", GridLayout.CellLayout.Rectangle,
            GridPalette.CellSizing.Manual, Vector3.one, GridLayout.CellSwizzle.XYZ);
        var prefab = PrefabUtility.LoadPrefabContents(path);
        var map = prefab.GetComponentInChildren<Tilemap>();
        for (int i = 0; i < tiles.Length; i++) map.SetTile(new Vector3Int(i, 0, 0), tiles[i]);
        PrefabUtility.SaveAsPrefabAsset(prefab, path);
        PrefabUtility.UnloadPrefabContents(prefab);
    }

    static Tile MakeTile(string name, string main, string accent)
    {
        string path = Data + "/" + name + ".png";
        var texture = new Texture2D(32, 32);
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            bool highlighted = y >= 29 || (x < 2 && y > 4) || (y >= 6 && y <= 8 && x >= 23 && x <= 25);
            texture.SetPixel(x, y, ColorOf(highlighted ? accent : main));
        }
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        var sprite = ImportSprite(path, 32, FilterMode.Point);
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.colliderType = name == "Piso" ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        Save(tile, name + ".asset");
        return tile;
    }

    static Sprite ImportSprite(string path, float ppu, FilterMode filter)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = filter;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Transform Box(Transform parent, string name, Vector3 pos, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = pos;
        box.transform.localScale = size;
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(box.GetComponent<BoxCollider>());
        return box.transform;
    }

    static BoxCollider2D Trigger(string name, Vector2 position, Vector2 size)
    {
        var node = new GameObject(name);
        node.transform.position = position;
        var box = node.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = size;
        return box;
    }

    static void Wall(float x)
    {
        var node = new GameObject("Limite da sala");
        node.layer = terrain;
        node.transform.position = new Vector3(x, 2.8f, 0);
        node.AddComponent<BoxCollider2D>().size = new Vector2(.35f, 7);
    }

    static Material MakeMaterial(string name, string hex, bool emission = false)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) {name = name, color = ColorOf(hex)};
        material.SetFloat("_Smoothness", .25f);
        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", material.color * .7f);
        }
        Save(material, name + ".asset");
        return material;
    }

    static Color ColorOf(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    static void Save(Object asset, string name) => AssetDatabase.CreateAsset(asset, Data + "/" + name);
}
