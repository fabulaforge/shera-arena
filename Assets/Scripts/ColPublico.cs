using UnityEngine;
using System.Collections.Generic;

public static class ColPublico
{
    static readonly Color Madera = new Color32(91, 68, 49, 255);
    static readonly Color MaderaClara = new Color32(119, 91, 64, 255);
    static readonly Color Piel = new Color32(178, 137, 103, 255);
    static readonly Color PielClara = new Color32(204, 163, 126, 255);
    static readonly Color Sandalia = new Color32(78, 53, 37, 255);
    static readonly Color Sombra = new Color32(66, 54, 45, 255);
    static readonly Color Metal = new Color32(153, 129, 87, 255);

    static readonly Color[] Tunicas =
    {
        new Color32(132, 91, 65, 255), new Color32(112, 119, 92, 255),
        new Color32(166, 145, 112, 255), new Color32(89, 105, 115, 255),
        new Color32(139, 101, 91, 255), new Color32(135, 127, 105, 255),
        new Color32(105, 91, 79, 255), new Color32(158, 125, 91, 255),
        new Color32(103, 112, 97, 255), new Color32(143, 111, 103, 255),
        new Color32(122, 124, 119, 255), new Color32(154, 139, 114, 255)
    };

    static readonly Color[] Bordes =
    {
        new Color32(184, 149, 104, 255), new Color32(173, 158, 119, 255),
        new Color32(110, 78, 55, 255), new Color32(156, 133, 97, 255),
        new Color32(181, 145, 115, 255), new Color32(104, 91, 73, 255),
        new Color32(168, 136, 94, 255), new Color32(112, 99, 79, 255),
        new Color32(173, 151, 110, 255), new Color32(107, 86, 70, 255),
        new Color32(175, 158, 130, 255), new Color32(113, 83, 61, 255)
    };

    static readonly Color[] Cabellos =
    {
        new Color32(55, 42, 34, 255), new Color32(79, 54, 39, 255),
        new Color32(102, 77, 57, 255), new Color32(47, 43, 40, 255),
        new Color32(115, 92, 69, 255), new Color32(77, 68, 58, 255),
        new Color32(53, 45, 39, 255), new Color32(91, 64, 46, 255),
        new Color32(128, 116, 98, 255), new Color32(60, 48, 40, 255),
        new Color32(90, 78, 65, 255), new Color32(50, 45, 41, 255)
    };

    public static void Crear(Transform root)
    {
        if (root == null) return;

        const int variantes = 12;
        const int sectores = 11;
        const int filas = 6;
        const int total = 220;

        var modelos = new GameObject[variantes];
        for (int v = 0; v < variantes; v++)
        {
            var malla = new ColMesh();
            ConstruirPersona(malla, v);
            modelos[v] = malla.Bake(root, "Espectador romano variante " + (v + 1));
        }

        var extras = new bool[sectores, filas];
        for (int i = 0; i < 22; i++)
        {
            int indice = (i * 17 + 5) % (sectores * filas);
            extras[indice / filas, indice % filas] = true;
        }

        var usados = new bool[variantes];
        int persona = 0;

        for (int sector = 1; sector <= sectores; sector++)
        {
            for (int fila = 0; fila < filas; fila++)
            {
                int cantidad = extras[sector - 1, fila] ? 4 : 3;

                for (int asiento = 0; asiento < cantidad && persona < total; asiento++)
                {
                    int variante = persona % variantes;
                    float desplazamiento = cantidad == 3
                        ? (asiento - 1) * 7f
                        : (asiento - 1.5f) * 6f;

                    desplazamiento += Ruido(sector, fila, asiento) * 1.2f;
                    desplazamiento = Mathf.Clamp(desplazamiento, -11.5f, 11.5f);

                    float angulo = (sector * 30f + desplazamiento) * Mathf.Deg2Rad;
                    float radio = 8.2f + fila * 0.9f;
                    Vector3 posicion = new Vector3(
                        Mathf.Sin(angulo) * radio,
                        2.58f + fila * 0.50f,
                        Mathf.Cos(angulo) * radio
                    );

                    GameObject instancia;
                    if (!usados[variante])
                    {
                        instancia = modelos[variante];
                        usados[variante] = true;
                    }
                    else
                    {
                        instancia = Object.Instantiate(modelos[variante], root, false);
                    }

                    instancia.name = "Espectador " + persona.ToString("000");
                    instancia.transform.SetParent(root, false);
                    instancia.transform.localPosition = posicion;
                    instancia.transform.localRotation = Quaternion.LookRotation(
                        new Vector3(-posicion.x, 0f, -posicion.z),
                        Vector3.up
                    );
                    instancia.transform.localScale = Vector3.one;

                    ColMovimiento.Registrar(
                        instancia.transform,
                        variante,
                        persona * 0.371f + sector * 0.83f + fila * 0.19f
                    );
                    persona++;
                }
            }
        }
    }

    static float Ruido(int sector, int fila, int asiento)
    {
        int n = sector * 73856093 ^ fila * 19349663 ^ asiento * 83492791;
        n = (n << 13) ^ n;
        int h = (n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff;
        return (h / 1073741823.5f) - 1f;
    }

    internal static void ConstruirPersona(ColMesh m, int v, bool imperial=false)
    {
        Color tunica = imperial ? new Color(.56f,.07f,.17f) : Tunicas[v];
        Color borde = imperial ? new Color(.98f,.71f,.23f) : Bordes[v];
        Color cabello = Cabellos[v];
        Color pliegue = Color.Lerp(tunica, Sombra, 0.22f);

        // Túnica, cinturón, pliegues y faldón sobre las piernas.
        m.Cylinder(new Vector3(0f, 1.055f, 0f), new Vector3(0.62f, 0.87f, 0.42f), Quaternion.identity, tunica);
        m.Ball(new Vector3(0f, 1.39f, 0f), new Vector3(0.67f, 0.30f, 0.43f), Quaternion.identity, tunica);
        m.Box(new Vector3(0f, 0.845f, 0.012f), new Vector3(0.63f, 0.065f, 0.435f), Quaternion.identity, borde);
        m.Box(new Vector3(0f, 0.80f, 0.224f), new Vector3(0.62f, 0.045f, 0.025f), Quaternion.identity, borde);

        for (int i = -2; i <= 2; i++)
        {
            float x = i * 0.095f;
            m.Box(new Vector3(x, 1.055f, 0.214f), new Vector3(0.022f, 0.69f, 0.018f),
                Quaternion.Euler(0f, 0f, i * 1.6f), (i % 2 == 0) ? borde : pliegue);
        }

        m.Ball(new Vector3(0f, 0.565f, 0.31f), new Vector3(0.66f, 0.19f, 0.56f), Quaternion.identity, tunica);
        m.Box(new Vector3(0f, 0.475f, 0.51f), new Vector3(0.62f, 0.035f, 0.035f), Quaternion.identity, borde);

        // Piernas flexionadas, pantorrillas y sandalias.
        for (int lado = -1; lado <= 1; lado += 2)
        {
            Vector3 cadera = new Vector3(lado * 0.16f, 0.57f, 0.10f);
            Vector3 rodilla = new Vector3(lado * 0.245f, 0.49f + (v % 3) * 0.012f, 0.52f);
            Vector3 tobillo = new Vector3(lado * 0.245f, 0.13f, 0.67f);

            Segmento(m, cadera, rodilla, 0.115f, tunica);
            m.Ball(rodilla, new Vector3(0.23f, 0.20f, 0.22f), Quaternion.identity, tunica);
            Segmento(m, rodilla, tobillo, 0.072f, Piel);
            m.Ball(tobillo, new Vector3(0.16f, 0.14f, 0.17f), Quaternion.identity, Piel);

            m.Box(new Vector3(lado * 0.245f, 0.045f, 0.79f),
                new Vector3(0.22f, 0.07f, 0.34f), Quaternion.identity, Sandalia);
            Segmento(m,
                new Vector3(lado * 0.245f - 0.08f, 0.09f, 0.69f),
                new Vector3(lado * 0.245f + 0.08f, 0.09f, 0.83f),
                0.022f, MaderaClara);
            Segmento(m,
                new Vector3(lado * 0.245f + 0.08f, 0.09f, 0.69f),
                new Vector3(lado * 0.245f - 0.08f, 0.09f, 0.83f),
                0.022f, MaderaClara);

            for (int dedo = 0; dedo < 3; dedo++)
            {
                float dx = (dedo - 1) * 0.045f;
                m.Ball(new Vector3(lado * 0.245f + dx, 0.086f, 0.94f),
                    new Vector3(0.045f, 0.045f, 0.075f), Quaternion.identity, PielClara);
            }
        }

        // Brazos con gestos variados, mangas, antebrazos y manos.
        for (int lado = -1; lado <= 1; lado += 2)
        {
            Vector3 hombro = new Vector3(lado * 0.29f, 1.35f, 0.015f);
            Vector3 codo;
            Vector3 mano;

            switch (v % 6)
            {
                case 1:
                    codo = new Vector3(lado * 0.47f, 1.18f, 0.08f);
                    mano = lado > 0
                        ? new Vector3(0.53f, 1.57f, 0.39f)
                        : new Vector3(-0.22f, 0.69f, 0.46f);
                    break;
                case 2:
                    codo = new Vector3(lado * 0.52f, 1.16f, 0.05f);
                    mano = new Vector3(lado * 0.72f, 1.23f, 0.30f);
                    break;
                case 3:
                    codo = new Vector3(lado * 0.47f, 1.17f, 0.08f);
                    mano = lado > 0
                        ? new Vector3(0.04f, 1.14f, 0.37f)
                        : new Vector3(-0.23f, 0.67f, 0.47f);
                    break;
                case 4:
                    codo = new Vector3(lado * 0.48f, 1.17f, 0.09f);
                    mano = lado > 0
                        ? new Vector3(0.28f, 1.47f, 0.34f)
                        : new Vector3(-0.55f, 0.50f, 0.20f);
                    break;
                case 5:
                    codo = new Vector3(lado * 0.52f, 1.10f, 0.10f);
                    mano = lado > 0
                        ? new Vector3(0.72f, 0.94f, 0.34f)
                        : new Vector3(-0.22f, 0.68f, 0.45f);
                    break;
                default:
                    codo = new Vector3(lado * 0.45f, 1.12f, 0.10f);
                    mano = new Vector3(lado * 0.22f, 0.68f, 0.46f);
                    break;
            }

            Segmento(m, hombro, codo, 0.105f, tunica);
            m.Ball(codo, new Vector3(0.19f, 0.19f, 0.19f), Quaternion.identity, tunica);
            Segmento(m, codo, mano, 0.064f, (v % 3 == 0) ? PielClara : Piel);
            Mano(m, mano, v, lado);
        }

        // Cuello, cabeza y rasgos orientados hacia +Z.
        m.Cylinder(new Vector3(0f, 1.48f, 0f), new Vector3(0.19f, 0.20f, 0.19f), Quaternion.identity, Piel);
        m.Ball(new Vector3(0f, 1.67f, 0f), new Vector3(0.34f, 0.39f, 0.30f), Quaternion.identity, Piel);
        m.Ball(new Vector3(0f, 1.665f, 0.158f), new Vector3(0.082f, 0.105f, 0.105f), Quaternion.identity, PielClara);

        for (int lado = -1; lado <= 1; lado += 2)
        {
            m.Ball(new Vector3(lado * 0.105f, 1.69f, 0.135f),
                new Vector3(0.040f, 0.035f, 0.025f), Quaternion.identity, Sombra);
            Segmento(m, new Vector3(lado * 0.07f, 1.735f, 0.146f),
                new Vector3(lado * 0.14f, 1.73f, 0.13f), 0.014f, cabello);
            m.Ball(new Vector3(lado * 0.173f, 1.66f, 0f),
                new Vector3(0.065f, 0.095f, 0.075f), Quaternion.identity, Piel);
        }

        Peinado(m, v, cabello);

        // Barbas y bigotes en varias de las figuras.
        if (v == 2 || v == 5 || v == 8 || v == 11)
        {
            m.Ball(new Vector3(0f, 1.525f, 0.105f), new Vector3(0.22f, 0.15f, 0.17f),
                Quaternion.identity, cabello);
            m.Ball(new Vector3(0f, 1.625f, 0.151f), new Vector3(0.14f, 0.045f, 0.045f),
                Quaternion.identity, cabello);
        }

        // Fíbula y bandas decorativas discretas.
        m.Ball(new Vector3(0.22f, 1.34f, 0.205f), new Vector3(0.075f, 0.075f, 0.035f),
            Quaternion.identity, Metal);
        if (v % 3 == 0)
        {
            Segmento(m, new Vector3(-0.22f, 1.43f, 0.15f),
                new Vector3(0.20f, 0.93f, 0.20f), 0.025f, borde);
        }
    }

    static void Peinado(ColMesh m, int v, Color cabello)
    {
        m.Ball(new Vector3(0f, 1.825f, -0.005f), new Vector3(0.35f, 0.17f, 0.31f),
            Quaternion.identity, cabello);

        switch (v % 4)
        {
            case 0:
                m.Ball(new Vector3(0f, 1.79f, 0.135f), new Vector3(0.31f, 0.10f, 0.15f),
                    Quaternion.identity, cabello);
                break;
            case 1:
                for (int i = 0; i < 7; i++)
                {
                    float x = (i - 3) * 0.075f;
                    float y = 1.84f + (i % 2) * 0.025f;
                    m.Ball(new Vector3(x, y, 0.10f), new Vector3(0.10f, 0.105f, 0.11f),
                        Quaternion.identity, cabello);
                }
                break;
            case 2:
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    Segmento(m, new Vector3(lado * 0.15f, 1.79f, 0.02f),
                        new Vector3(lado * 0.18f, 1.54f, 0.015f), 0.045f, cabello);
                    for (int i = 0; i < 3; i++)
                    {
                        m.Ball(new Vector3(lado * 0.18f, 1.69f - i * 0.065f, 0.02f),
                            new Vector3(0.06f, 0.06f, 0.06f), Quaternion.identity, cabello);
                    }
                }
                break;
            default:
                m.Ball(new Vector3(0.12f, 1.82f, -0.10f), new Vector3(0.17f, 0.15f, 0.17f),
                    Quaternion.identity, cabello);
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    m.Ball(new Vector3(lado * 0.16f, 1.66f, 0.02f),
                        new Vector3(0.075f, 0.12f, 0.09f), Quaternion.identity, cabello);
                }
                break;
        }
    }

    static void Mano(ColMesh m, Vector3 centro, int variante, int lado)
    {
        Color piel = (variante % 3 == 0) ? PielClara : Piel;
        m.Ball(centro, new Vector3(0.12f, 0.105f, 0.105f), Quaternion.identity, piel);

        Vector3 direccion = centro.y > 1.32f ? Vector3.up : Vector3.forward;
        for (int i = 0; i < 4; i++)
        {
            float lateral = (i - 1.5f) * 0.034f;
            Vector3 inicio = centro + new Vector3(lateral, -0.012f, 0.015f);
            Vector3 fin = inicio + direccion * (0.075f + (i == 1 || i == 2 ? 0.018f : 0f));
            fin.x += lateral * 0.18f;
            Segmento(m, inicio, fin, 0.014f, piel);
        }

        Vector3 pulgarInicio = centro + new Vector3(lado * 0.045f, 0f, 0.015f);
        Vector3 pulgarFin = pulgarInicio + new Vector3(lado * 0.045f, 0.025f, 0.055f);
        Segmento(m, pulgarInicio, pulgarFin, 0.018f, piel);
    }

    static void Segmento(ColMesh m, Vector3 a, Vector3 b, float radio, Color color)
    {
        Vector3 delta = b - a;
        float longitud = delta.magnitude;
        if (longitud < 0.001f) return;

        Quaternion rotacion = Quaternion.FromToRotation(Vector3.up, delta / longitud);
        m.Cylinder((a + b) * 0.5f,
            new Vector3(radio * 2f, longitud + radio * 0.35f, radio * 2f),
            rotacion, color);
        m.Ball(a, Vector3.one * (radio * 2f), Quaternion.identity, color);
        m.Ball(b, Vector3.one * (radio * 2f), Quaternion.identity, color);
    }
}

