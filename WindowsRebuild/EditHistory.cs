using System;
using System.Collections.Generic;
namespace OrthoDesign;
internal sealed class EditHistory {
 readonly Stack<(Action Undo, Action Redo)> undo = new();
 readonly Stack<(Action Undo, Action Redo)> redo = new();
 bool replaying;
 public bool CanUndo => !replaying && undo.Count != 0;
 public bool CanRedo => !replaying && redo.Count != 0;
 public void Record(Action undoAction, Action redoAction) {
  if(replaying) return;
  ArgumentNullException.ThrowIfNull(undoAction);
  ArgumentNullException.ThrowIfNull(redoAction);
  undo.Push((undoAction,redoAction)); redo.Clear();
 }
 public void Undo() => Replay(undo,redo,true);
 public void Redo() => Replay(redo,undo,false);
 void Replay(Stack<(Action Undo, Action Redo)> from, Stack<(Action Undo, Action Redo)> to,bool backwards) {
  if(replaying || from.Count==0)return;
  var edit=from.Peek(); replaying=true;
  try { if(backwards)edit.Undo();else edit.Redo();from.Pop();to.Push(edit); }
  finally { replaying=false; }
 }
 public void Clear() { if(replaying)return;undo.Clear();redo.Clear(); }
}
