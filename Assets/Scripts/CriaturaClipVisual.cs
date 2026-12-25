using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>Plays baked Idle/Attack clips. ArenaEnemy remains the damage authority.</summary>
[DisallowMultipleComponent]
public sealed class CriaturaClipVisual : MonoBehaviour, IArenaVisual
{
    Animator animator;
    AnimationClip idle;
    AnimationClip attack;
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    AnimationClipPlayable idlePlayable;
    AnimationClipPlayable attackPlayable;
    float attackUntil;
    bool attacking;

    public void Bind(Transform visualRoot, string resource)
    {
        animator = visualRoot ? visualRoot.GetComponentInChildren<Animator>(true) : null;
        if (!animator && visualRoot) animator = visualRoot.gameObject.AddComponent<Animator>();
        if (!animator) return;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>(resource))
        {
            if (!clip) continue;
            if (!idle && clip.name.IndexOf("Idle", System.StringComparison.OrdinalIgnoreCase) >= 0) idle = clip;
            if (!attack && clip.name.IndexOf("Attack", System.StringComparison.OrdinalIgnoreCase) >= 0) attack = clip;
        }

        if (!idle && !attack) return;
        graph = PlayableGraph.Create("CriaturaClipVisual");
        mixer = AnimationMixerPlayable.Create(graph, 2);
        if (idle)
        {
            idlePlayable = AnimationClipPlayable.Create(graph, idle);
            idlePlayable.SetApplyFootIK(false);
            idlePlayable.SetDuration(double.MaxValue);
            graph.Connect(idlePlayable, 0, mixer, 0);
        }
        if (attack)
        {
            attackPlayable = AnimationClipPlayable.Create(graph, attack);
            attackPlayable.SetApplyFootIK(false);
            graph.Connect(attackPlayable, 0, mixer, 1);
        }
        var output = AnimationPlayableOutput.Create(graph, "Criatura", animator);
        output.SetSourcePlayable(mixer);
        mixer.SetInputWeight(0, idle ? 1f : 0f);
        mixer.SetInputWeight(1, idle ? 0f : 1f);
        graph.Play();
    }

    public void BeginTelegraph(float seconds)
    {
        if (!attackPlayable.IsValid()) return;
        attacking = true;
        float duration = Mathf.Max(.2f, seconds + .45f);
        attackUntil = Time.time + duration;
        attackPlayable.SetTime(0);
        attackPlayable.SetSpeed(attack.length / duration);
        mixer.SetInputWeight(0, 0f);
        mixer.SetInputWeight(1, 1f);
    }

    public void Impact()
    {
        if (!attacking || !attackPlayable.IsValid() || !attack) return;
        attackPlayable.SetTime(attack.length * .55f);
    }

    void Update()
    {
        if (!attacking || Time.time < attackUntil) return;
        attacking = false;
        if (idlePlayable.IsValid())
        {
            mixer.SetInputWeight(0, 1f);
            mixer.SetInputWeight(1, 0f);
        }
    }

    void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }
}
