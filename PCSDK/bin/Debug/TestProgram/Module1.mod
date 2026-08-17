
MODULE Module1
	CONST robtarget p10:=[[404.69,-140.36,366.58],[6.86151E-05,0.000141565,-1,1.62372E-05],[-1,-1,-1,0],[9E+09,9E+09,9E+09,9E+09,9E+09,9E+09]];
	CONST jointtarget phome:=[[0,0,0,0,0,0],[9E+09,9E+09,9E+09,9E+09,9E+09,9E+09]];
	PROC main()
		MoveAbsJ phome\NoEOffs, v1000, z50, tool0;
	ENDPROC
	PROC Routine1()
		<SMT>
	ENDPROC

ENDMODULE