`timescale 1ns/1ps
module hdlgen_rs_demo_tb;
    reg clk=0, rst=1, in_valid=0; reg [7:0] sym_in=0; wire out_valid; wire [7:0] sym_out;
    always #5 clk = ~clk;
    hdlgen_rs_demo dut(.clk(clk),.rst(rst),.in_valid(in_valid),.sym_in(sym_in),.out_valid(out_valid),.sym_out(sym_out));
    initial begin
        repeat(2) @(posedge clk); rst = 0;
        @(negedge clk); in_valid = 1; sym_in = 8'd21; @(posedge clk); #1;
        if (!out_valid || sym_out !== 8'd151) $fatal(1);
        $display("PASS: hdlgen_rs_demo"); $finish;
    end
endmodule