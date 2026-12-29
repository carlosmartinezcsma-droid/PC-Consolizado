using System;
using System.IO;
using LiteDB;
class Seed {
 static void Main(){
  Directory.CreateDirectory("library");
  File.WriteAllText("library/database.json","{\"Version\":4}");
  using(var d=new LiteDatabase("library/filterpresets.db"))
  using(var c=new LiteDatabase("library/categories.db")){
   var order=new BsonArray();
   foreach(string name in new[]{"Juegos","Multimedia","Apps","Navegadores","Comunicaciones","Emuladores","Biblioteca"}){
    Guid id=Guid.NewGuid();
    var settings=new BsonDocument();
    if(name!="Biblioteca"){
     Guid category=Guid.NewGuid();
     c.GetCollection("Category").Insert(new BsonDocument{{"_id",category},{"Name",name}});
     settings["Category"]=new BsonDocument{{"Ids",new BsonArray{category}}};
    }
    d.GetCollection("FilterPreset").Insert(new BsonDocument{{"_id",id},{"Name",name},{"Settings",settings},{"ShowInFullscreeQuickSelection",true}});
    order.Add(id);
   }
   d.GetCollection("FilterPresetsSettings").Insert(new BsonDocument{{"_id",0},{"SortingOrder",order}});
  }
 }
}
