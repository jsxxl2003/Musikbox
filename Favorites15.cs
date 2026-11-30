using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Windows.Forms;using Musikbox;
class Favorites15 {
 static void Check(bool v,string s){if(!v)throw new Exception(s);Console.WriteLine("PASS "+s);}
 [STAThread]static int Main(){string root=Path.Combine(Path.GetTempPath(),"MW-Favoriten-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);try{
 string file=Path.Combine(root,"Favoriten.json"),a=Path.Combine(root,"A.mp3"),b=Path.Combine(root,"B.mp3");File.WriteAllText(a,"Unverändert");byte[] original=File.ReadAllBytes(a);
 var choices=new FavoriteChoices(file);Check(!choices.Get(a).HasValue,"Unberührte Titel verlangen kein Entfernen fremder Favoriten");choices.Set(a,true);choices.Set(b,false);var reload=new FavoriteChoices(file);Check(reload.Get(a)==true&&reload.Get(b)==false,"Gesetzter und ausdrücklich entfernter Stern bleiben nach Neustart erhalten");Check(File.ReadAllBytes(a).SequenceEqual(original),"Lokaler Stern verändert weder MP3 noch Tags");
 var copy=new Song{Source=a,Favorite=true}.Copy();Check(copy.Favorite==true,"Projektkopie erhält Favoritenwahl");
 using(var grid=new StudioSongGrid()){grid.Columns.Add("Interpret","Interpret");grid.Columns.Add("Titel","Titel");grid.Columns.Add("Album","Album");grid.Columns.Add("Quelle","Dateiname");TagColumns.Standard(grid);Check(grid.Columns.Contains("Favorit")&&grid.Columns["Favorit"].ReadOnly&&grid.Columns["Favorit"].Visible,"Sternspalte sichtbar und von Dateitag-Editierung getrennt");grid.Columns["Favorit"].DisplayIndex=2;StudioColumnLayout.Save(grid,Path.Combine(root,"Spalten.tsv"));grid.Columns["Favorit"].DisplayIndex=0;StudioColumnLayout.Load(grid,Path.Combine(root,"Spalten.tsv"));Check(grid.Columns["Favorit"].DisplayIndex==2,"Sternspaltenposition wird wiederhergestellt");}
 using(var editor=new SideTagEditor()){bool clicked=false;editor.AppleFavoritesRequested+=()=>clicked=true;editor.AppleFavoritesButton.PerformClick();Check(clicked,"Sichtbarer Button im Metadatenmenü löst Übernahme aus");}
 Console.WriteLine("Apple-Favoriten: lokale Persistenz und Windows-Steuerelemente geprüft. Reale iPhone-Sitzung bleibt Geräteprüfung.");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{try{Directory.Delete(root,true);}catch{}}}
}
