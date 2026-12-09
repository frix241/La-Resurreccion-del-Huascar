# Laboratorio 10 · Formulación, diseño y prototipo MVC

El informe de formulación y sus diagramas se entregan juntos en `lab10/lab10.docx` como documentación académica externa al repositorio.

## Incremento reproducible

1. Abrir el proyecto con Unity 6000.6.8f1 y cargar `Assets/_LRH/Scenes/Main.unity`.
2. Pulsar **Play**. Seleccionar **Ecos del Pacífico** y cambiar la dificultad en la introducción.
3. Pulsar **Iniciar misión**, resolver el objetivo y comprobar que la primera victoria permite continuar a **Convoy bajo fuego**.

La vista `GameUi` emite solicitudes de campaña. El controlador `GameRoot` consulta a `Progress` y `Campaign`, crea la misión y presenta su resultado. Los [detalles del flujo](../../docs/CAMPANA_MVC_Y_RENDIMIENTO.md) enlazan su implementación y las pruebas.

El entorno del prototipo usa Unity para importar, compilar y ejecutar el juego. El proyecto `Tests/CoreChecks/CoreChecks.csproj` permite verificar `LRH.Core` con .NET 10 sin abrir Unity.
