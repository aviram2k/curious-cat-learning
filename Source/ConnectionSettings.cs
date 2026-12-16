using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Education2k
{
    public partial class MainWindow
    {
        readonly bool connectionPreview;
        CancellationTokenSource connectionCheck;
        bool connectionReady;
        string connectionError;
        Action connectionPage;
        TextBlock settingsConnectionStatus, settingsConnectionError;
        Expander connectionDetails;

        void RefreshConnectionStatus()
        {
            string status = connectionPreview ? "תצוגת בדיקה" : connectionReady ? "מחובר ל־Codex" :
                connectionError != null ? "החיבור אינו זמין" : "בודק חיבור ל־Codex…";
            string color = connectionReady ? "#176F65" : connectionError != null ? "#98543E" : "#6B6D45";
            var active = codex.ModelSelection;
            connection.Text = "● " + status + " · " + active.Label + active.RecommendationNote(codex.ModelRecommendation);
            connection.Foreground = Brush(color);

            if (settingsConnectionStatus == null || currentPage != connectionPage) return;
            settingsConnectionStatus.Text = status;
            settingsConnectionStatus.Foreground = Brush(color);
            settingsConnectionError.Text = connectionError;
            connectionDetails.Visibility = connectionError == null ? Visibility.Collapsed : Visibility.Visible;
        }

        async Task CheckConnection(bool replace = false)
        {
            if (connectionPreview || lifetime.IsCancellationRequested) return;
            if (connectionCheck != null)
            {
                if (!replace) return;
                connectionCheck.Cancel();
            }
            var check = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            connectionCheck = check;
            connectionReady = false;
            connectionError = null;
            RefreshConnectionStatus();
            try
            {
                await codex.ModelCatalog();
                if (check.IsCancellationRequested) return;
                RefreshConnectionStatus();
                await codex.Check(check.Token);
                if (!check.IsCancellationRequested) connectionReady = true;
            }
            catch (Exception e)
            {
                if (!check.IsCancellationRequested) connectionError = e.Message;
            }
            finally
            {
                if (connectionCheck == check)
                {
                    connectionCheck = null;
                    if (!lifetime.IsCancellationRequested) RefreshConnectionStatus();
                }
                check.Dispose();
            }
        }

        void ShowConnection()
        {
            Save();
            if (connectionPage != null && currentPage == connectionPage) return;
            Action back = currentPage ?? ShowLogin;
            connectionPage = delegate { RenderConnection(back); };
            connectionPage();
        }

        async void RenderConnection(Action back)
        {
            Page("חיבור והגדרות", "בחירת המודל שישמש ליצירת מבחנים ולבדיקת תשובות פתוחות.", connectionPage);
            var modelPanel = Panel();
            modelPanel.Children.Add(Text("מודל ורמת חשיבה", 23));
            var loading = Text("טוענים את רשימת המודלים מ־Codex…", 16);
            modelPanel.Children.Add(loading);
            var modelCard = Card(modelPanel);
            body.Children.Add(modelCard);

            var details = Panel();
            details.Children.Add(Text("חיבור ל־Codex", 23));
            settingsConnectionStatus = Text("", 17);
            details.Children.Add(settingsConnectionStatus);
            details.Children.Add(Text("החיבור משתמש בחשבון ChatGPT במחשב הזה. השימוש כפוף למכסת החשבון.", 16));
            details.Children.Add(Text("ביצירת מבחן נשלח חומר הלימוד. בבדיקת תשובה פתוחה נשלחים השאלה והתשובה, ללא שם התלמיד.", 15, "#596F76"));
            settingsConnectionError = Text("", 14);
            connectionDetails = new Expander { Header = "פרטי התקלה בחיבור", Content = settingsConnectionError, Margin = new Thickness(0, 8, 0, 12) };
            details.Children.Add(connectionDetails);
            var login = Button("התחברות לחשבון ChatGPT", delegate {
                Run("ממתינים להשלמת ההתחברות בדפדפן…", async ct => { await codex.Login(ct); await CheckConnection(true); });
            });
            var recheck = Button("בדיקת החיבור מחדש", async delegate { await CheckConnection(true); });
            login.IsEnabled = recheck.IsEnabled = !connectionPreview;
            details.Children.Add(login);
            details.Children.Add(recheck);
            body.Children.Add(Card(details));
            body.Children.Add(Button("חזרה", back));
            RefreshConnectionStatus();

            try
            {
                var catalog = await codex.ModelCatalog();
                if (lifetime.IsCancellationRequested || !body.Children.Contains(modelCard)) return;
                modelPanel.Children.Remove(loading);
                AddModelControls(modelPanel, catalog);
                RefreshConnectionStatus();
            }
            catch (Exception e) { loading.Text = "לא ניתן להציג את רשימת המודלים. " + e.Message; }
        }

        void AddModelControls(StackPanel panel, CodexModels catalog)
        {
            var current = codex.ModelSelection;
            var recommended = catalog.Recommendation;
            var recommendationName = catalog.Options.First(option => option.Model == recommended.Model).Name;
            panel.Children.Add(Text("המלצת Codex · ‎" + recommendationName + "‎ · חשיבה " + CodexModels.EffortLabel(recommended.Effort), 18, "#176F65"));
            panel.Children.Add(Text("זו נקודת פתיחה שמאזנת בין מהירות לבין היכולת לעבד חומרי לימוד ולבדוק תשובות פתוחות.", 15));
            if (!catalog.FromCodex && !connectionPreview)
                panel.Children.Add(Text("רשימת החשבון אינה זמינה כרגע. אלו אפשרויות ברירת מחדל, והזמינות שלהן תיבדק בחיבור ל־Codex.", 15, "#98543E"));

            var modelBox = ModelPicker("מודל");
            var effortBox = ModelPicker("רמת חשיבה");
            foreach (var option in catalog.Options)
                modelBox.Items.Add(new ComboBoxItem { Content = "‎" + option.Name + "‎", Tag = option });
            if (!catalog.Options.Any(option => option.Model == current.Model))
            {
                var saved = new CodexModelOption(current.Model, current.Model, new[] { current.Effort }, current.Effort);
                modelBox.Items.Add(new ComboBoxItem { Content = "‎" + current.Model + "‎ · בחירה שמורה", Tag = saved });
                panel.Children.Add(Text("המודל השמור אינו מופיע ברשימה הנוכחית. אפשר לבחור מודל אחר אם החיבור אליו נכשל.", 15, "#98543E"));
            }

            Action<string> selectEffort = value => {
                effortBox.SelectedItem = effortBox.Items.Cast<ComboBoxItem>().FirstOrDefault(item => (string)item.Tag == value);
            };
            modelBox.SelectionChanged += delegate {
                var option = (CodexModelOption)((ComboBoxItem)modelBox.SelectedItem).Tag;
                var previous = effortBox.SelectedItem as ComboBoxItem;
                string effort = previous != null && option.Efforts.Contains((string)previous.Tag) ? (string)previous.Tag : option.DefaultEffort;
                effortBox.Items.Clear();
                foreach (string level in option.Efforts)
                    effortBox.Items.Add(new ComboBoxItem { Tag = level, Content = CodexModels.EffortLabel(level) + " (‎" + level + "‎)" });
                selectEffort(effort);
            };
            Action<CodexModelChoice> select = value => {
                modelBox.SelectedItem = modelBox.Items.Cast<ComboBoxItem>().Single(item => ((CodexModelOption)item.Tag).Model == value.Model);
                if (effortBox.Items.Cast<ComboBoxItem>().Any(item => (string)item.Tag == value.Effort)) selectEffort(value.Effort);
            };
            select(current);

            var fields = new Grid { Margin = new Thickness(0, 6, 0, 12) };
            fields.ColumnDefinitions.Add(new ColumnDefinition());
            fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            fields.ColumnDefinitions.Add(new ColumnDefinition());
            var modelField = Panel(); modelField.Children.Add(Text("מודל", 16)); modelField.Children.Add(modelBox);
            var effortField = Panel(); effortField.Children.Add(Text("רמת חשיבה", 16)); effortField.Children.Add(effortBox);
            fields.Children.Add(modelField); Grid.SetColumn(effortField, 2); fields.Children.Add(effortField);
            panel.Children.Add(fields);

            var savedStatus = Text("", 15, "#176F65");
            var actions = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            var save = Button("שמירת ההגדרות", async delegate {
                if (operation != null) return;
                try
                {
                    var option = (CodexModelOption)((ComboBoxItem)modelBox.SelectedItem).Tag;
                    var selection = new CodexModelChoice(option.Model, (string)((ComboBoxItem)effortBox.SelectedItem).Tag);
                    codex.SaveModelSelection(selection);
                    savedStatus.Text = "הבחירה נשמרה ותשמש בפניות הבאות ל־Codex.";
                    RefreshConnectionStatus();
                    await CheckConnection(true);
                }
                catch (Exception e) { Error(e); }
            }, true);
            save.Margin = new Thickness(0, 0, 0, 8);
            var useRecommendation = Button("בחירת ההמלצה", delegate { select(recommended); });
            useRecommendation.Margin = new Thickness(8, 0, 0, 8);
            actions.Children.Add(save); actions.Children.Add(useRecommendation);
            panel.Children.Add(actions);
            panel.Children.Add(savedStatus);
            modelBox.SelectionChanged += delegate { savedStatus.Text = ""; };
            effortBox.SelectionChanged += delegate { savedStatus.Text = ""; };
        }

        static ComboBox ModelPicker(string label)
        {
            var picker = new ComboBox { FontSize = 17, MinHeight = 43, Padding = new Thickness(10, 7, 10, 7), VerticalContentAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(picker, label);
            return picker;
        }
    }
}
