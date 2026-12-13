using TMPro;
using Spine.Unity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public sealed class EstacaoJogo : MonoBehaviour
{
    public Rigidbody2D player;
    public Transform visual;
    public SkeletonAnimation axel;
    public Collider2D shell, panel, exit;
    public Collider2D[] pickups;
    public LayerMask solids;
    public Transform door, gameplayCamera;
    public Transform[] fuseModels;
    public Light powerLight;
    public PlayableDirector cutscene;
    public Behaviour cinematicCamera;
    public GameObject menu, hud, ending;
    public GameObject[] inventoryIcons;
    public TMP_Text objective, slot, sector;
    private enum Phase { Menu, Search, Cinematic, Exit, Won }
    private Phase phase;
    private float move;
    private bool jump;
    private float cameraStartX, cameraSpeed;
    private int collected;
    private string axelState;
    private bool grounded;

    public void Play()
    {
        phase = Phase.Search;
        menu.SetActive(false);
        hud.SetActive(true);
        player.simulated = true;
    }

    public void Restart() => SceneManager.LoadScene(gameObject.scene.buildIndex);
    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Start()
    {
        cameraStartX = gameplayCamera.position.x;
        grounded = true;
        cutscene.stopped += FinishCutscene;
        player.simulated = false;
    }

    private void OnDestroy() => cutscene.stopped -= FinishCutscene;

    private void Update()
    {
        if (phase == Phase.Menu || phase == Phase.Won || phase == Phase.Cinematic) return;
        var keys = Keyboard.current;
        if (keys == null) return;
        move = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0)
             - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0);
        jump |= keys.spaceKey.wasPressedThisFrame;
        if (move != 0)
        {
            // O esqueleto do Axel está voltado para a esquerda na pose original.
            Vector3 scale = visual.localScale;
            scale.x = -move * Mathf.Abs(scale.x);
            visual.localScale = scale;
        }
        AnimateAxel(grounded ? (move == 0 ? "Idle" : "Run") : (player.linearVelocity.y >= 0 ? "Jump" : "Jump_airborne"));
        if (phase == Phase.Search)
        {
            CollectFuses();
            bool nearPanel = shell.IsTouching(panel);
            int missing = pickups.Length - collected;
            if (missing == 0)
                objective.text = nearPanel ? "[E]  Instalar os três fusíveis" : "Leve os três fusíveis ao painel de saída";
            else
                objective.text = nearPanel
                    ? (missing == 1 ? "Painel bloqueado. Falta 1 fusível." : $"Painel bloqueado. Faltam {missing} fusíveis.")
                    : "Explore a estação e recolha os fusíveis";
            if (nearPanel && missing == 0 && keys.eKey.wasPressedThisFrame) StartCutscene();
        }
        if (phase == Phase.Exit && shell.IsTouching(exit))
        {
            phase = Phase.Won;
            player.linearVelocity = Vector2.zero;
            player.simulated = false;
            hud.SetActive(false);
            ending.SetActive(true);
        }
    }

    private void AnimateAxel(string state)
    {
        if (!axel || axelState == state) return;
        axelState = state;
        axel.AnimationState.SetAnimation(0, state, state != "Jump");
    }

    private void CollectFuses()
    {
        for (int i = 0; i < pickups.Length; i++)
        {
            var pickup = pickups[i];
            if (!pickup.gameObject.activeSelf) continue;
            fuseModels[i].Rotate(0, 65 * Time.deltaTime, 0, Space.World);
            if (!shell.IsTouching(pickup)) continue;
            pickup.gameObject.SetActive(false);
            inventoryIcons[i].SetActive(true);
            collected++;
            slot.text = $"{collected} / {pickups.Length}";
        }
    }

    private void LateUpdate()
    {
        if (phase == Phase.Menu) return;
        Vector3 position = gameplayCamera.position;
        float targetX = cameraStartX + Mathf.Clamp(player.transform.position.x + 2f, -6f, 48f);
        position.x = Mathf.SmoothDamp(position.x, targetX, ref cameraSpeed, .32f);
        gameplayCamera.position = position;
        float x = player.position.x;
        sector.text = x < 10f ? "01   MANUTENÇÃO" : x < 28f ? "02   ARMAZENAMENTO" : "03   DISTRIBUIÇÃO";
    }

    private void FixedUpdate()
    {
        if (phase != Phase.Search && phase != Phase.Exit) return;
        Bounds bounds = shell.bounds;
        grounded = Physics2D.OverlapBox(
            new Vector2(bounds.center.x, bounds.min.y), new Vector2(.57f, .16f), 0, solids);
        player.linearVelocity = new Vector2(move * 5.4f, jump && grounded ? 9.8f : player.linearVelocity.y);
        jump = false;
    }

    private void StartCutscene()
    {
        phase = Phase.Cinematic;
        move = 0;
        jump = false;
        player.linearVelocity = Vector2.zero;
        player.simulated = false;
        foreach (var icon in inventoryIcons) icon.SetActive(false);
        slot.text = $"0 / {pickups.Length}";
        hud.SetActive(false);
        if (cinematicCamera) cinematicCamera.enabled = true;
        AnimateAxel("Idle");
        cutscene.Play();
    }

    private void FinishCutscene(PlayableDirector director)
    {
        if (phase != Phase.Cinematic) return;
        phase = Phase.Exit;
        if (cinematicCamera) cinematicCamera.enabled = false;
        door.localPosition = new Vector3(door.localPosition.x, 4.55f, door.localPosition.z);
        powerLight.intensity = 16;
        player.simulated = true;
        objective.text = "Energia restaurada. Atravesse a saída.";
        hud.SetActive(true);
    }
}