MODULE MainModule
	PERS tooldata MyTool:=[TRUE,[[31.792631019,0,229.638935148],[0.945518576,0,0.325568154,0]],[1,[0,0,1],[1,0,0,0],0,0,0]];
	CONST robtarget pHome:=[[457.69,0.00,160.96],[8.42541E-10,6.54965E-38,-1,-1.47236E-38],[0,0,0,1],[9E+09,9E+09,9E+09,9E+09,9E+09,9E+09]];
	CONST robtarget pPickUp:=[[-53.751,-550.874,49.999888334],[0.000000076,0.707106781,0.707106781,0.000000076],[-2,-1,0,1],[9E9,9E9,9E9,9E9,9E9,9E9]];
	CONST robtarget pPutDown:=[[143.913,507.535,49.999918781],[0.000000076,-0.707106781,0.707106781,-0.000000076],[0,-1,0,1],[9E9,9E9,9E9,9E9,9E9,9E9]];
	
PROC main()
	MoveJ pHome, v1000, z100, MyTool;
	MoveJ Offs(pPickUp,0,0,100),v1000,z100,MyTool\WObj:=wobj0;
	MoveL pPickUp,v1000,fine,MyTool\WObj:=wobj0;
	Set doGripper;
	WaitTime 0.5;
	MoveL Offs(pPickUp,0,0,100),v1000,z100,MyTool\WObj:=wobj0;
	MoveJ pHome, v1000, z100, MyTool;
	MoveJ Offs(pPutDown,0,0,100),v1000,z100,MyTool\WObj:=wobj0;
	MoveL pPutDown,v1000,fine,MyTool\WObj:=wobj0;
	Reset doGripper;
	WaitTime 0.5;
	MoveL Offs(pPutDown,0,0,100),v1000,z100,MyTool\WObj:=wobj0;
ENDPROC

ENDMODULE