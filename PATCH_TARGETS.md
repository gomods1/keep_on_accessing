# Patch targets

- `UnityEngine.Input.get_mousePosition` (prefix, `Mining/VirtualPointer`): the only patch, in both games. Active only while a round runs. Verified 2026-12-27 on Unity 6000.4.3f1.
Everything else is read from public or private members (publicized reference) or pressed through Unity UI events.
