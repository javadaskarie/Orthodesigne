using System;
using System.Collections.Generic;
namespace OrthoDesign;
internal sealed class EditHistory {
 readonly Stack<(Action Undo, Action Redo)> undo = new();
 readonly Stack<(Action Undo, Action Redo)> redo = new();
 public bool CanUndo => undo.Count != 0;
 public bool CanRedo => redo.Count != 0;
 public void Record(Action undoAction, Action redoAction) { undo.Push((undoAction,redoAction)); redo.Clear(); }
 public void Undo() { if(!CanUndo)return; var edit=undo.Peek(); edit.Undo(); undo.Pop(); redo.Push(edit); }
 public void Redo() { if(!CanRedo)return; var edit=redo.Peek(); edit.Redo(); redo.Pop(); undo.Push(edit); }
 public void Clear() { undo.Clear(); redo.Clear(); }
}
