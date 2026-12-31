# Smooth Startup

Opcjonalne uruchamianie aplikacji użytkownika po potwierdzeniu gotowości pulpitu.

- `Program.cs` odczytuje Run, StartupApproved i skróty z katalogów Autostart użytkownika oraz komputera. Filtruje wpisy i uruchamia je bez podnoszenia uprawnień.
- Wspólny `Kit/Core.cs` odczytuje opcję autostartu. Moduł wymaga aktywnej sesji Smooth Shell.
- Odczyt obejmuje też 32-bitowe wpisy komputera. Osobna opcja `RunOnce` uruchamia obsługiwane jednorazowe programy bieżącego użytkownika.
