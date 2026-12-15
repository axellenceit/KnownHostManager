Imports System.Collections.ObjectModel
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.IO
Imports System.Linq
Imports System.Net.Sockets
Imports System.Runtime.CompilerServices
Imports System.Text
Imports System.Text.Json
Imports System.Threading.Tasks
Imports System.Windows
Imports System.Windows.Media
Imports Microsoft.Win32

Namespace KnownHostManager
Partial Public Class MainWindow
    Inherits Window

    Private _knownHostsPath As String
    Private ReadOnly _settingsPath As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KnownHostManager", "settings.json")
    Private ReadOnly _groups As New ObservableCollection(Of HostGroup)()
    Private _loadedLines As String() = Array.Empty(Of String)()
    Private _refreshing As Boolean

    Public Sub New()
        InitializeComponent()
        _knownHostsPath = LoadConfiguredPath()
        HostsList.ItemsSource = _groups
        PathText.Text = _knownHostsPath
        AddHandler Loaded, Async Sub(sender, e)
                               Await RefreshAsync()
                           End Sub
    End Sub

    Private Async Sub Refresh_Click(sender As Object, e As RoutedEventArgs)
        Await RefreshAsync()
    End Sub

    Private Async Sub ChooseFile_Click(sender As Object, e As RoutedEventArgs)
        Dim initialDirectory = Path.GetDirectoryName(_knownHostsPath)
        Dim dialog As New OpenFileDialog With {
            .Title = "known_hosts-Datei auswählen",
            .Filter = "OpenSSH known_hosts (known_hosts)|known_hosts|Alle Dateien (*.*)|*.*",
            .FileName = Path.GetFileName(_knownHostsPath),
            .CheckFileExists = True,
            .RestoreDirectory = True
        }
        If Not String.IsNullOrWhiteSpace(initialDirectory) AndAlso Directory.Exists(initialDirectory) Then dialog.InitialDirectory = initialDirectory
        If dialog.ShowDialog(Me) <> True Then Return

        _knownHostsPath = dialog.FileName
        PathText.Text = _knownHostsPath
        Try
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath))
            Await File.WriteAllTextAsync(_settingsPath, JsonSerializer.Serialize(_knownHostsPath), New UTF8Encoding(False))
        Catch ex As Exception
            MessageBox.Show("Die Datei wird für diese Sitzung verwendet, der Pfad konnte aber nicht gespeichert werden." & Environment.NewLine & Environment.NewLine & ex.Message, "Einstellung konnte nicht gespeichert werden", MessageBoxButton.OK, MessageBoxImage.Warning)
        End Try
        Await RefreshAsync()
    End Sub

    Private Function LoadConfiguredPath() As String
        Try
            If File.Exists(_settingsPath) Then
                Dim configuredPath = JsonSerializer.Deserialize(Of String)(File.ReadAllText(_settingsPath))
                If Not String.IsNullOrWhiteSpace(configuredPath) Then Return configuredPath
            End If
        Catch
            ' Fall back to the signed-in user's default known_hosts file when settings are unreadable.
        End Try
        Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh", "known_hosts")
    End Function

    Private Async Function RefreshAsync() As Task
        If _refreshing Then Return
        _refreshing = True
        FooterText.Text = "Erreichbarkeit wird geprüft …"
        Try
            Dim lines As String() = If(File.Exists(_knownHostsPath), Await File.ReadAllLinesAsync(_knownHostsPath), Array.Empty(Of String)())
            _loadedLines = CType(lines.Clone(), String())
            _groups.Clear()
            Dim parsed As New List(Of HostEntry)()
            For i As Integer = 0 To lines.Length - 1
                Dim line = lines(i)
                If String.IsNullOrWhiteSpace(line) OrElse line.TrimStart().StartsWith("#", StringComparison.Ordinal) Then Continue For
                Dim fields = line.Split(CType(Nothing, Char()), StringSplitOptions.RemoveEmptyEntries)
                Dim hostFieldIndex = If(fields.Length > 0 AndAlso fields(0).StartsWith("@", StringComparison.Ordinal), 1, 0)
                If fields.Length <= hostFieldIndex + 1 Then Continue For
                Dim hostField = fields(hostFieldIndex)
                For Each host In hostField.Split(","c, StringSplitOptions.RemoveEmptyEntries)
                    parsed.Add(New HostEntry(host, i, line, hostField, fields(hostFieldIndex + 1), host.StartsWith("|1|", StringComparison.Ordinal), host.Contains("*"c) OrElse host.Contains("?"c) OrElse host.StartsWith("!", StringComparison.Ordinal)))
                Next
            Next

            For Each destination In parsed.GroupBy(Function(entry) If(entry.IsHashed, entry.DisplayHost, entry.DisplayHost.ToUpperInvariant()), StringComparer.Ordinal)
                Dim group As New HostGroup(destination.First().DisplayHost)
                For Each entry In destination
                    group.Entries.Add(entry)
                Next
                _groups.Add(group)
            Next
            CountText.Text = _groups.Count.ToString() & " " & If(_groups.Count = 1, "Ziel", "Ziele")
            EmptyState.Visibility = If(_groups.Count = 0, Visibility.Visible, Visibility.Collapsed)

            Dim checks = _groups.Select(Function(group) CheckReachabilityAsync(group))
            Await Task.WhenAll(checks)
            FooterText.Text = $"Zuletzt aktualisiert: {DateTime.Now:HH:mm}   ·   Statusprüfung über TCP-Port 22"
        Catch ex As Exception
            FooterText.Text = $"Datei konnte nicht gelesen werden: {ex.Message}"
        Finally
            _refreshing = False
        End Try
    End Function

    Private Shared Async Function CheckReachabilityAsync(group As HostGroup) As Task
        If group.IsHashed OrElse group.IsPattern Then
            group.SetStatus("Nicht prüfbar", "#FF8D99A8")
            Return
        End If
        Dim endpoint = ParseEndpoint(group.DisplayHost)
        Try
            Using client As New TcpClient()
                Dim connectTask = client.ConnectAsync(endpoint.Host, endpoint.Port)
                Dim timeoutTask = Task.Delay(TimeSpan.FromSeconds(2))
                If Await Task.WhenAny(connectTask, timeoutTask) IsNot connectTask Then
                    group.SetStatus("Nicht erreichbar", "#FFFF6575")
                    Return
                End If
                Await connectTask
                group.SetStatus("Erreichbar", "#FF43D18B")
            End Using
        Catch
            group.SetStatus("Nicht erreichbar", "#FFFF6575")
        End Try
    End Function

    Private Shared Function ParseEndpoint(value As String) As (Host As String, Port As Integer)
        If value.StartsWith("[", StringComparison.Ordinal) AndAlso value.Contains("]"c) Then
            Dim closeIndex = value.IndexOf("]"c)
            Dim host = value.Substring(1, closeIndex - 1)
            Dim port As Integer
            If closeIndex + 2 < value.Length AndAlso value(closeIndex + 1) = ":"c AndAlso Integer.TryParse(value.Substring(closeIndex + 2), port) Then Return (host, port)
            Return (host, 22)
        End If
        Return (value, 22)
    End Function

    Private Async Sub Delete_Click(sender As Object, e As RoutedEventArgs)
        Dim button = TryCast(sender, FrameworkElement)
        Dim group = TryCast(If(button Is Nothing, Nothing, button.Tag), HostGroup)
        If group Is Nothing Then Return
        Dim question As String = "Alle " & group.Entries.Count.ToString() & " Einträge für das Ziel " & group.DisplayHost & " aus known_hosts entfernen?" & Environment.NewLine & Environment.NewLine & "Beim nächsten SSH-Aufruf wird der Fingerprint erneut abgefragt."
        Dim answer = MessageBox.Show(question, "Ziel entfernen", MessageBoxButton.YesNo, MessageBoxImage.Warning)
        If answer <> MessageBoxResult.Yes Then Return
        Try
            Dim lines = (Await File.ReadAllLinesAsync(_knownHostsPath)).ToList()
            If Not lines.SequenceEqual(_loadedLines, StringComparer.Ordinal) Then
                MessageBox.Show("Die Datei wurde seit dem Laden geändert. Bitte aktualisieren und erneut versuchen.", "Datei geändert", MessageBoxButton.OK, MessageBoxImage.Information)
                Await RefreshAsync()
                Return
            End If
            For i As Integer = lines.Count - 1 To 0 Step -1
                Dim line = lines(i)
                If String.IsNullOrWhiteSpace(line) OrElse line.TrimStart().StartsWith("#", StringComparison.Ordinal) Then Continue For
                Dim fields = line.Split(CType(Nothing, Char()), StringSplitOptions.RemoveEmptyEntries)
                Dim hostFieldIndex = If(fields.Length > 0 AndAlso fields(0).StartsWith("@", StringComparison.Ordinal), 1, 0)
                If fields.Length <= hostFieldIndex + 1 Then Continue For
                Dim hostField = fields(hostFieldIndex)
                Dim hosts = hostField.Split(","c, StringSplitOptions.RemoveEmptyEntries)
                Dim hostComparison = If(group.IsHashed, StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase)
                Dim remaining = hosts.Where(Function(host) Not String.Equals(host, group.DisplayHost, hostComparison)).ToArray()
                If remaining.Length = hosts.Length Then Continue For
                If remaining.Length = 0 Then
                    lines.RemoveAt(i)
                Else
                    Dim newHostField = String.Join(",", remaining)
                    Dim startIndex = line.IndexOf(hostField, StringComparison.Ordinal)
                    lines(i) = line.Substring(0, startIndex) & newHostField & line.Substring(startIndex + hostField.Length)
                End If
            Next
            Directory.CreateDirectory(Path.GetDirectoryName(_knownHostsPath))
            Dim tempPath = _knownHostsPath & ".tmp"
            Await File.WriteAllLinesAsync(tempPath, lines, New UTF8Encoding(False))
            File.Move(tempPath, _knownHostsPath, True)
            Await RefreshAsync()
        Catch ex As Exception
            MessageBox.Show("Das Ziel konnte nicht entfernt werden." & Environment.NewLine & Environment.NewLine & ex.Message, "Fehler", MessageBoxButton.OK, MessageBoxImage.Error)
        End Try
    End Sub

End Class

Public NotInheritable Class HostEntry
    Public Sub New(displayHost As String, lineIndex As Integer, originalLine As String, hostField As String, keyType As String, isHashed As Boolean, isPattern As Boolean)
        Me.DisplayHost = displayHost
        Me.LineIndex = lineIndex
        Me.OriginalLine = originalLine
        Me.HostField = hostField
        Me.KeyType = keyType
        Me.IsHashed = isHashed
        Me.IsPattern = isPattern
    End Sub

    Public ReadOnly Property DisplayHost As String
    Public ReadOnly Property LineIndex As Integer
    Public ReadOnly Property OriginalLine As String
    Public ReadOnly Property HostField As String
    Public ReadOnly Property KeyType As String
    Public ReadOnly Property IsHashed As Boolean
    Public ReadOnly Property IsPattern As Boolean
    Public ReadOnly Property Detail As String
        Get
            If IsHashed Then Return $"Gehashter Host  ·  {KeyType}"
            If IsPattern Then Return $"Host-Muster  ·  {KeyType}"
            Return $"SSH-Fingerprint gespeichert  ·  {KeyType}"
        End Get
    End Property
End Class

Public NotInheritable Class HostGroup
    Implements INotifyPropertyChanged

    Private _statusText As String = "Wird geprüft …"
    Private _statusBrush As Brush = New SolidColorBrush(Color.FromRgb(141, 153, 168))
    Private _isExpanded As Boolean

    Public Sub New(displayHost As String)
        Me.DisplayHost = displayHost
    End Sub

    Public ReadOnly Property DisplayHost As String
    Public ReadOnly Property Entries As New ObservableCollection(Of HostEntry)()
    Public ReadOnly Property EntryCountLabel As String
        Get
            Return If(Entries.Count = 1, "1 gespeicherter Fingerprint", $"{Entries.Count} gespeicherte Fingerprints")
        End Get
    End Property
    Public ReadOnly Property IsHashed As Boolean
        Get
            Return Entries.Count > 0 AndAlso Entries(0).IsHashed
        End Get
    End Property
    Public ReadOnly Property IsPattern As Boolean
        Get
            Return Entries.Count > 0 AndAlso Entries(0).IsPattern
        End Get
    End Property
    Public Property StatusText As String
        Get
            Return _statusText
        End Get
        Private Set(value As String)
            _statusText = value
            OnPropertyChanged()
        End Set
    End Property
    Public Property StatusBrush As Brush
        Get
            Return _statusBrush
        End Get
        Private Set(value As Brush)
            _statusBrush = value
            OnPropertyChanged()
        End Set
    End Property
    Public Property IsExpanded As Boolean
        Get
            Return _isExpanded
        End Get
        Set(value As Boolean)
            If _isExpanded = value Then Return
            _isExpanded = value
            OnPropertyChanged()
        End Set
    End Property

    Public Sub SetStatus(text As String, color As String)
        StatusText = text
        StatusBrush = New SolidColorBrush(CType(ColorConverter.ConvertFromString(color), Color))
    End Sub

    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

    Private Sub OnPropertyChanged(<CallerMemberName> Optional propertyName As String = Nothing)
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propertyName))
    End Sub
End Class
End Namespace
